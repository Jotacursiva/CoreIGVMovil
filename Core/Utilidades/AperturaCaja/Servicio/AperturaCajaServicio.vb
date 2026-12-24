Imports System.Threading
Imports CoreIGVMovil.AperturaCajaModels
Imports CoreIGVMovil.CorrelativoModels

Namespace Core

    Public Class AperturaCajaServicio
        Inherits ServicioBase
        Implements IAperturaCajaServicio

        Private ReadOnly _consultaSql As IAperturaCajaConsultaSql
        Private ReadOnly _correlativoSql As ICorrelativoConsultaSql
        Private ReadOnly _sesionCaja As ISesionCaja

        Public Sub New(FabricaConexion As IFabricaConexion,
                       ConsultaSql As IAperturaCajaConsultaSql,
                       CorrelativoSql As ICorrelativoConsultaSql,
                       SesionCaja As ISesionCaja)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
            _correlativoSql = CorrelativoSql
            _sesionCaja = SesionCaja
        End Sub

        Public Async Function ServicioValidarORegistrarCajaAsync(Datos As DatosAperturaCaja,
                                                                 Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoValidacionCaja)) Implements IAperturaCajaServicio.ServicioValidarORegistrarCajaAsync
            If Datos Is Nothing Then
                Return ResultadoSql(Of ResultadoValidacionCaja).Fallo("Los datos para validar la apertura de caja son obligatorios.")
            End If

            If String.IsNullOrWhiteSpace(Datos.IdDispositivo) Then
                Return ResultadoSql(Of ResultadoValidacionCaja).Fallo("No se pudo identificar el equipo para validar la apertura de caja.")
            End If

            If String.IsNullOrWhiteSpace(Datos.CodigoUsuario) Then
                Return ResultadoSql(Of ResultadoValidacionCaja).Fallo("El código de usuario es obligatorio para validar la apertura de caja.")
            End If

            Dim idDispositivoLimpio As String = Datos.IdDispositivo.Trim()
            Dim codigoUsuarioLimpio As String = Datos.CodigoUsuario.Trim()
            Dim localidadLimpia As String = If(Datos.Localidad, String.Empty).Trim()

            Return Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Dim resCaja = Await _consultaSql.ConsultaObtenerCajaAbiertaPorEquipoAsync(
                        Conexion,
                        Transaccion,
                        idDispositivoLimpio,
                        Cts).ConfigureAwait(False)

                    If resCaja Is Nothing OrElse Not resCaja.Exitoso Then
                        Return ResultadoSql(Of ResultadoValidacionCaja).Fallo(
                            If(String.IsNullOrWhiteSpace(resCaja?.MensajeError),
                               "No se pudo verificar el estado de caja en este equipo.",
                               resCaja.MensajeError))
                    End If

                    Dim cajaAbierta = resCaja.Datos

                    If cajaAbierta IsNot Nothing AndAlso cajaAbierta.IdApertura > 0 Then
                        Dim etiquetaCaja As String = If(String.IsNullOrWhiteSpace(cajaAbierta.CodigoCajaFormateado),
                                                        $"#{cajaAbierta.IdApertura}",
                                                        cajaAbierta.CodigoCajaFormateado)

                        If String.Equals(cajaAbierta.CodigoUsuario.Trim(), codigoUsuarioLimpio, StringComparison.OrdinalIgnoreCase) Then
                            _sesionCaja.EstablecerCajaActiva(cajaAbierta)
                            Return ResultadoSql(Of ResultadoValidacionCaja).Exito(New ResultadoValidacionCaja With {
                                .Estado = EstadoValidacionCaja.PermitirCajaPropia,
                                .CajaActiva = cajaAbierta,
                                .Mensaje = $"Caja {etiquetaCaja} retomada correctamente."
                            })
                        End If

                        _sesionCaja.LimpiarCajaActiva()
                        Dim titular As String = If(String.IsNullOrWhiteSpace(cajaAbierta.NombreUsuario),
                                                   cajaAbierta.LoginUsuario,
                                                   $"{cajaAbierta.NombreUsuario} ({cajaAbierta.LoginUsuario})")
                        Dim mensajeBloqueo As String = $"No puedes ingresar en este equipo porque existe una caja abierta ({etiquetaCaja}) por {titular} desde el {cajaAbierta.FechaApertura:dd/MM/yyyy HH:mm}. Debe cerrarse primero."

                        Return ResultadoSql(Of ResultadoValidacionCaja).Exito(New ResultadoValidacionCaja With {
                            .Estado = EstadoValidacionCaja.BloqueadaPorOtroUsuario,
                            .CajaActiva = cajaAbierta,
                            .Mensaje = mensajeBloqueo
                        })
                    End If

                    Dim solicitudCorrelativo As New SolicitudCorrelativo With {
                        .ClaveTipo = TiposCorrelativo.AperturaCaja,
                        .CodigoUsuario = codigoUsuarioLimpio,
                        .Localidad = localidadLimpia,
                        .IdDispositivo = idDispositivoLimpio
                    }

                    Dim resCorrelativo = Await _correlativoSql.ConsultaObtenerSiguienteCorrelativoAsync(
                        Conexion,
                        Transaccion,
                        solicitudCorrelativo,
                        Cts).ConfigureAwait(False)

                    If resCorrelativo Is Nothing OrElse Not resCorrelativo.Exitoso OrElse resCorrelativo.Datos Is Nothing Then
                        _sesionCaja.LimpiarCajaActiva()
                        Return ResultadoSql(Of ResultadoValidacionCaja).Fallo(
                            If(String.IsNullOrWhiteSpace(resCorrelativo?.MensajeError),
                               "No se pudo generar el correlativo de caja para el vendedor.",
                               resCorrelativo.MensajeError))
                    End If

                    Dim datosRegistro As New DatosAperturaCaja With {
                        .NumeroCajaVendedor = resCorrelativo.Datos.Numero,
                        .CodigoCajaFormateado = resCorrelativo.Datos.NumeroFormateado,
                        .IdDispositivo = idDispositivoLimpio,
                        .NombreEquipo = If(String.IsNullOrWhiteSpace(Datos.NombreEquipo), Environment.MachineName, Datos.NombreEquipo.Trim()),
                        .CodigoUsuario = codigoUsuarioLimpio,
                        .LoginUsuario = If(String.IsNullOrWhiteSpace(Datos.LoginUsuario), codigoUsuarioLimpio, Datos.LoginUsuario.Trim()),
                        .NombreUsuario = If(String.IsNullOrWhiteSpace(Datos.NombreUsuario), Datos.LoginUsuario, Datos.NombreUsuario.Trim()),
                        .Localidad = localidadLimpia,
                        .MontoInicial = Datos.MontoInicial,
                        .Observacion = If(Datos.Observacion, String.Empty).Trim()
                    }

                    Dim resNueva = Await _consultaSql.ConsultaRegistrarAperturaCajaAsync(
                        Conexion,
                        Transaccion,
                        datosRegistro,
                        Cts).ConfigureAwait(False)

                    If resNueva Is Nothing OrElse Not resNueva.Exitoso OrElse resNueva.Datos Is Nothing Then
                        _sesionCaja.LimpiarCajaActiva()
                        Return ResultadoSql(Of ResultadoValidacionCaja).Fallo(
                            If(String.IsNullOrWhiteSpace(resNueva?.MensajeError),
                               "No se pudo registrar la apertura de caja en este equipo.",
                               resNueva.MensajeError))
                    End If

                    _sesionCaja.EstablecerCajaActiva(resNueva.Datos)
                    Return ResultadoSql(Of ResultadoValidacionCaja).Exito(New ResultadoValidacionCaja With {
                        .Estado = EstadoValidacionCaja.PermitirCajaNuevaRegistrada,
                        .CajaActiva = resNueva.Datos,
                        .Mensaje = $"Apertura de caja {resNueva.Datos.CodigoCajaFormateado} registrada correctamente."
                    })
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioObtenerCajaAbiertaEquipoAsync(IdDispositivo As String,
                                                                    Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb)) Implements IAperturaCajaServicio.ServicioObtenerCajaAbiertaEquipoAsync
            If String.IsNullOrWhiteSpace(IdDispositivo) Then
                Return ResultadoSql(Of CajaAbiertaDb).Fallo("El identificador del equipo es obligatorio.")
            End If

            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(Conexion)
                    Return Await _consultaSql.ConsultaObtenerCajaAbiertaPorEquipoAsync(
                        Conexion,
                        Nothing,
                        IdDispositivo.Trim(),
                        Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioCerrarCajaActivaAsync(CodigoUsuarioCierre As String,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAperturaCajaServicio.ServicioCerrarCajaActivaAsync
            If Not _sesionCaja.TieneCajaActiva OrElse Not _sesionCaja.IdAperturaActiva.HasValue Then
                Return ResultadoSql.Fallo("No existe una caja activa en la sesión actual.")
            End If

            If String.IsNullOrWhiteSpace(CodigoUsuarioCierre) Then
                Return ResultadoSql.Fallo("El código del usuario que cierra la caja es obligatorio.")
            End If

            Dim idApertura As Long = _sesionCaja.IdAperturaActiva.Value

            Dim resultado = Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Return Await _consultaSql.ConsultaCerrarCajaAsync(
                        Conexion,
                        Transaccion,
                        idApertura,
                        CodigoUsuarioCierre.Trim(),
                        Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)

            If resultado IsNot Nothing AndAlso resultado.Exitoso Then
                _sesionCaja.LimpiarCajaActiva()
            End If

            Return resultado
        End Function

    End Class

End Namespace