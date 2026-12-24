Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.MonedasModels

Namespace Core

    Public Class MonedaServicio
        Inherits ServicioBase
        Implements IMonedaServicio

        Private ReadOnly _consultaSql As IMonedaConsultaSql

        Public Sub New(FabricaConexion As IFabricaConexion, ConsultaSql As IMonedaConsultaSql)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
        End Sub

        Public Async Function ServicioObtenerConfiguracionActivaAsync(Cts As CancellationToken) As Task(Of ResultadoSql(Of PaqueteConfiguracionMonedas)) Implements IMonedaServicio.ServicioObtenerConfiguracionActivaAsync
            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(Conexion)
                    Return Await _consultaSql.ConsultaObtenerConfiguracionActivaAsync(Conexion, Nothing, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioObtenerMediosPagoPorOperacionAsync(Operacion As TipoOperacionCaja,
                                                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of MedioPagoDb))) Implements IMonedaServicio.ServicioObtenerMediosPagoPorOperacionAsync
            Dim res = Await ServicioObtenerConfiguracionActivaAsync(Cts).ConfigureAwait(False)
            If res Is Nothing OrElse Not res.Exitoso OrElse res.Datos Is Nothing Then
                Return ResultadoSql(Of List(Of MedioPagoDb)).Fallo(If(res?.MensajeError, "No se pudieron obtener los medios de pago."))
            End If

            Dim filtrados As List(Of MedioPagoDb)
            Select Case Operacion
                Case TipoOperacionCaja.Venta
                    filtrados = res.Datos.MediosPagoActivos.Where(Function(m) m.AplicaVenta).ToList()
                Case TipoOperacionCaja.Abono
                    filtrados = res.Datos.MediosPagoActivos.Where(Function(m) m.AplicaAbono).ToList()
                Case TipoOperacionCaja.Devolucion
                    filtrados = res.Datos.MediosPagoActivos.Where(Function(m) m.AplicaDevolucion).ToList()
                Case TipoOperacionCaja.Vuelto
                    filtrados = res.Datos.MediosPagoActivos.Where(Function(m) m.AplicaVuelto).ToList()
                Case Else
                    filtrados = New List(Of MedioPagoDb)()
            End Select

            Return ResultadoSql(Of List(Of MedioPagoDb)).Exito(filtrados)
        End Function

        Public Async Function ServicioActualizarTasaAsync(Datos As DatosActualizarTasa,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql) Implements IMonedaServicio.ServicioActualizarTasaAsync
            If Datos Is Nothing OrElse String.IsNullOrWhiteSpace(Datos.CodigoMoneda) Then
                Return ResultadoSql.Fallo("Debe seleccionar una moneda válida.")
            End If

            If Datos.NuevoFactorCambio <= 0D Then
                Return ResultadoSql.Fallo("El factor de cambio debe ser mayor a cero.")
            End If

            Dim op As String = If(Datos.NuevaOperacionHaciaPrincipal, String.Empty).Trim().ToUpperInvariant()
            If op <> "M" AndAlso op <> "D" Then
                Return ResultadoSql.Fallo("La operación hacia la moneda principal debe ser 'M' (multiplica) o 'D' (divide).")
            End If

            If String.IsNullOrWhiteSpace(Datos.CodigoUsuario) Then
                Return ResultadoSql.Fallo("El código de usuario es obligatorio para auditar el cambio de tasa.")
            End If

            Return Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Return Await _consultaSql.ConsultaActualizarTasaAsync(Conexion, Transaccion, Datos, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioCambiarMonedaPrincipalAsync(Datos As DatosCambioMonedaPrincipal,
                                                                 Cts As CancellationToken) As Task(Of ResultadoSql) Implements IMonedaServicio.ServicioCambiarMonedaPrincipalAsync
            If Datos Is Nothing OrElse String.IsNullOrWhiteSpace(Datos.NuevaMonedaPrincipal) Then
                Return ResultadoSql.Fallo("Debe indicar la nueva moneda principal.")
            End If

            If String.IsNullOrWhiteSpace(Datos.CodigoUsuario) Then
                Return ResultadoSql.Fallo("El código de usuario es obligatorio para cambiar la moneda principal.")
            End If

            If Datos.TasasRestantes IsNot Nothing Then
                For Each tasa In Datos.TasasRestantes
                    If tasa Is Nothing Then Continue For
                    If tasa.NuevoFactorCambio <= 0D Then
                        Return ResultadoSql.Fallo($"El factor de cambio para la moneda '{tasa.CodigoMoneda}' debe ser mayor a cero.")
                    End If
                    Dim op As String = If(tasa.NuevaOperacionHaciaPrincipal, String.Empty).Trim().ToUpperInvariant()
                    If op <> "M" AndAlso op <> "D" Then
                        Return ResultadoSql.Fallo($"La operación para la moneda '{tasa.CodigoMoneda}' debe ser 'M' o 'D'.")
                    End If
                Next
            End If

            Return Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Return Await _consultaSql.ConsultaCambiarMonedaPrincipalAsync(Conexion, Transaccion, Datos, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

    End Class

End Namespace