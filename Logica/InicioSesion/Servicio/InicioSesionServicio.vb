Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.Mensajeria

Namespace Logica

    Public Class InicioSesionServicio
        Inherits ServicioBase
        Implements IInicioSesionServicio

        Private Const DiasVigenciaHuellaPorDefecto As Integer = 30
        Private ReadOnly _consultaSql As IInicioSesionConsultaSql
        Private ReadOnly _sesionUsuario As ISesionUsuario
        Private ReadOnly _messenger As IMessenger
        Private ReadOnly _sesionCaja As ISesionCaja

        Public Sub New(FabricaConexion As IFabricaConexion,
                       ConsultaSql As IInicioSesionConsultaSql,
                       SesionUsuario As ISesionUsuario,
                       Messenger As IMessenger,
                       SesionCaja As ISesionCaja)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
            _sesionUsuario = SesionUsuario
            _messenger = Messenger
            _sesionCaja = SesionCaja
        End Sub

        Public Async Function ServicioIniciarSesionClaveAsync(Datos As DatosLoginClave, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionClaveAsync
            If Datos Is Nothing OrElse String.IsNullOrWhiteSpace(Datos.Usuario) OrElse String.IsNullOrWhiteSpace(Datos.Clave) Then
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Debe ingresar usuario y contraseña.")
            End If

            Dim usuarioEntrada As String = Datos.Usuario.Trim()
            Dim claveEntrada As String = Datos.Clave.Trim()
            Dim idDispositivo As String = If(String.IsNullOrWhiteSpace(Datos.IdDispositivo), String.Empty, Datos.IdDispositivo.Trim())
            Dim nombreDispositivo As String = If(String.IsNullOrWhiteSpace(Datos.NombreDispositivo), String.Empty, Datos.NombreDispositivo.Trim())

            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Dim resultadoConsulta = Await _consultaSql.ConsultaBuscarUsuarioPorLoginAsync(
    Conexion,
    Nothing,
    usuarioEntrada,
    Datos.VersionApp,
    Datos.Plataforma,
    Cts).ConfigureAwait(False)

                                                                              If resultadoConsulta Is Nothing OrElse Not resultadoConsulta.Exitoso Then
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo(If(String.IsNullOrWhiteSpace(resultadoConsulta?.MensajeError), "No se pudo consultar el usuario en el servidor.", resultadoConsulta.MensajeError))
                                                                              End If

                                                                              If resultadoConsulta.Datos Is Nothing OrElse resultadoConsulta.Datos.Usuario Is Nothing Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, Nothing, usuarioEntrada, MetodoSesion.CLAVE, "UsuarioNoExiste", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Usuario o clave incorrectos.")
                                                                              End If

                                                                              Dim paquete = resultadoConsulta.Datos
                                                                              Dim usuarioDb = paquete.Usuario
                                                                              Dim claveGuardada As String = If(usuarioDb.ClaveErp, String.Empty).Trim()
                                                                              usuarioDb.ClaveErp = String.Empty

                                                                              If Not usuarioDb.IsActivoErp Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, usuarioEntrada, MetodoSesion.CLAVE, "UsuarioInactivo", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en el sistema.")
                                                                              End If

                                                                              If Not usuarioDb.TienePerfilApk OrElse Not usuarioDb.IsActivoApk Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, usuarioEntrada, MetodoSesion.CLAVE, "InactivoApk", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en la aplicación.")
                                                                              End If

                                                                              If Not String.Equals(claveEntrada, claveGuardada, StringComparison.Ordinal) Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, usuarioEntrada, MetodoSesion.CLAVE, "ClaveInvalida", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Usuario o clave incorrectos.")
                                                                              End If

                                                                              Return Await ValidarYActivarPerfilAsync(Conexion, paquete, usuarioEntrada, MetodoSesion.CLAVE, idDispositivo, nombreDispositivo, False, Cts).ConfigureAwait(False)
                                                                          End Function,
                                                 Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioIniciarSesionHuellaAsync(Datos As DatosLoginHuella, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionHuellaAsync
            If Datos Is Nothing OrElse Datos.TokenHash Is Nothing OrElse Datos.TokenHash.Length = 0 OrElse String.IsNullOrWhiteSpace(Datos.IdDispositivo) Then
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("No se pudo validar la autenticación biométrica en el dispositivo.")
            End If

            Dim idDispositivo As String = Datos.IdDispositivo.Trim()
            Dim nombreDispositivo As String = If(String.IsNullOrWhiteSpace(Datos.NombreDispositivo), String.Empty, Datos.NombreDispositivo.Trim())

            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Dim resultadoConsulta = Await _consultaSql.ConsultaBuscarUsuarioPorHuellaAsync(
    Conexion,
    Nothing,
    Datos.TokenHash,
    idDispositivo,
    Datos.VersionApp,
    Datos.Plataforma,
    Cts).ConfigureAwait(False)
                                                                              If resultadoConsulta Is Nothing OrElse Not resultadoConsulta.Exitoso Then
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo(If(String.IsNullOrWhiteSpace(resultadoConsulta?.MensajeError), "No se pudo validar la sesión biométrica en el servidor.", resultadoConsulta.MensajeError))
                                                                              End If

                                                                              If resultadoConsulta.Datos Is Nothing OrElse resultadoConsulta.Datos.Usuario Is Nothing Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, Nothing, String.Empty, MetodoSesion.HUELLA, "HuellaNoValidaOExpirada", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("La sesión por huella no es válida o ha expirado. Inicie sesión con su contraseña.")
                                                                              End If

                                                                              Dim paquete = resultadoConsulta.Datos
                                                                              Dim usuarioDb = paquete.Usuario
                                                                              usuarioDb.ClaveErp = String.Empty
                                                                              Dim refUsuario As String = If(String.IsNullOrWhiteSpace(usuarioDb.LoginUsuario), usuarioDb.CodigoUsuario, usuarioDb.LoginUsuario)

                                                                              If Not usuarioDb.IsActivoErp Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "UsuarioInactivo", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en el sistema.")
                                                                              End If

                                                                              If Not usuarioDb.TienePerfilApk OrElse Not usuarioDb.IsActivoApk Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "InactivoApk", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en la aplicación.")
                                                                              End If

                                                                              If Not usuarioDb.IsHuellaActiva OrElse Not usuarioDb.IdSesionHuella.HasValue OrElse usuarioDb.IdSesionHuella.Value <= 0 Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "HuellaDesactivada", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El acceso por huella no está habilitado para este usuario.")
                                                                              End If

                                                                              Return Await ValidarYActivarPerfilAsync(Conexion, paquete, refUsuario, MetodoSesion.HUELLA, idDispositivo, nombreDispositivo, True, Cts).ConfigureAwait(False)
                                                                          End Function,
                                                 Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioActivarHuellaDispositivoAsync(Datos As DatosRegistrarHuella, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionServicio.ServicioActivarHuellaDispositivoAsync
            If Datos Is Nothing Then
                Return ResultadoSql.Fallo("Los datos para activar la huella son obligatorios.")
            End If

            If String.IsNullOrWhiteSpace(Datos.CodigoUsuario) Then
                Return ResultadoSql.Fallo("El código de usuario es obligatorio para activar la huella.")
            End If

            If String.IsNullOrWhiteSpace(Datos.IdDispositivo) Then
                Return ResultadoSql.Fallo("El identificador del dispositivo es obligatorio para activar la huella.")
            End If

            If Datos.TokenHash Is Nothing OrElse Datos.TokenHash.Length = 0 Then
                Return ResultadoSql.Fallo("El token de autenticación biométrica no es válido.")
            End If

            If Datos.DiasVigencia <= 0 Then
                Return ResultadoSql.Fallo("Los días de vigencia de la sesión biométrica deben ser mayores a cero.")
            End If

            Dim codigoUsuario As String = Datos.CodigoUsuario.Trim()
            Dim idDispositivo As String = Datos.IdDispositivo.Trim()
            Dim nombreDispositivo As String = If(String.IsNullOrWhiteSpace(Datos.NombreDispositivo), String.Empty, Datos.NombreDispositivo.Trim())

            Return Await ComenzarProcesoTransaccion(TipoBaseDatos.Principal, Async Function(Conexion, Transaccion)
                                                                                 Dim resultadoRegistro = Await _consultaSql.ConsultaRegistrarSesionHuellaAsync(Conexion, Transaccion, Datos, Cts).ConfigureAwait(False)

                                                                                 If resultadoRegistro Is Nothing OrElse Not resultadoRegistro.Exitoso Then
                                                                                     Return ResultadoSql.Fallo(If(String.IsNullOrWhiteSpace(resultadoRegistro?.MensajeError), "No se pudo activar la sesión por huella en el dispositivo.", resultadoRegistro.MensajeError))
                                                                                 End If

                                                                                 Await RegistrarAuditoriaAsync(Conexion, Transaccion, codigoUsuario, codigoUsuario, MetodoSesion.HUELLA, "ActivarHuellaExitoso", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)

                                                                                 Return ResultadoSql.Exito()
                                                                             End Function,
                                                    Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioRevocarHuellaDispositivoAsync(IdDispositivo As String, UsuarioIntentado As String, NombreDispositivo As String, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionServicio.ServicioRevocarHuellaDispositivoAsync
            If String.IsNullOrWhiteSpace(IdDispositivo) Then
                Return ResultadoSql.Fallo("El identificador del dispositivo no es válido para revocar la huella.")
            End If

            Dim idDispositivoLimpio As String = IdDispositivo.Trim()
            Dim usuarioLimpio As String = If(String.IsNullOrWhiteSpace(UsuarioIntentado), String.Empty, UsuarioIntentado.Trim())
            Dim nombreDispositivoLimpio As String = If(String.IsNullOrWhiteSpace(NombreDispositivo), String.Empty, NombreDispositivo.Trim())

            Return Await ComenzarProcesoTransaccion(TipoBaseDatos.Principal, Async Function(Conexion, Transaccion)
                                                                                 Dim resultadoRevocacion = Await _consultaSql.ConsultaRevocarHuellaDispositivoAsync(Conexion, Transaccion, idDispositivoLimpio, Cts).ConfigureAwait(False)

                                                                                 If resultadoRevocacion Is Nothing OrElse Not resultadoRevocacion.Exitoso Then
                                                                                     Return ResultadoSql.Fallo(If(String.IsNullOrWhiteSpace(resultadoRevocacion?.MensajeError), "No se pudo revocar la sesión por huella del dispositivo.", resultadoRevocacion.MensajeError))
                                                                                 End If

                                                                                 Await RegistrarAuditoriaAsync(Conexion, Transaccion, Nothing, usuarioLimpio, MetodoSesion.HUELLA, "RevocarHuellaExitoso", idDispositivoLimpio, nombreDispositivoLimpio, Cts).ConfigureAwait(False)

                                                                                 Return ResultadoSql.Exito()
                                                                             End Function,
                                                    Cts).ConfigureAwait(False)
        End Function

        Public Sub ServicioCerrarSesion() Implements IInicioSesionServicio.ServicioCerrarSesion
            _sesionUsuario.CerrarSesion()
            _sesionCaja.LimpiarCajaActiva()

            _messenger.Enviar(New InicioSesionMensajeriaSesionActualizada With {
                .IsAutenticado = False,
                .CodigoUsuario = String.Empty,
                .LoginUsuario = String.Empty,
                .NombreCompleto = String.Empty,
                .ClaveRol = String.Empty,
                .NombreRol = String.Empty,
                .NivelJerarquiaRol = 0,
                .ClaveOpcionInicial = String.Empty,
                .RutaInicialApp = String.Empty
            })
        End Sub

        Private Async Function ValidarYActivarPerfilAsync(Conexion As SqlConnection,
                                                          Paquete As ResultadoLoginPaquete,
                                                          UsuarioIntentado As String,
                                                          Metodo As String,
                                                          IdDispositivo As String,
                                                          NombreDispositivo As String,
                                                          ActualizarHuella As Boolean,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete))
            Dim usuarioDb = Paquete.Usuario

            Dim tieneRolActivo As Boolean = usuarioDb.IdRol.HasValue AndAlso
                                            usuarioDb.IdRol.Value > 0 AndAlso
                                            Not String.IsNullOrWhiteSpace(usuarioDb.ClaveRol) AndAlso
                                            Paquete.RolUsuario IsNot Nothing AndAlso
                                            Paquete.RolUsuario.Count > 0

            If Not usuarioDb.IsSuperUsuario AndAlso Not tieneRolActivo Then
                Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, UsuarioIntentado, Metodo, "SinRolActivo", IdDispositivo, NombreDispositivo, Cts).ConfigureAwait(False)
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene un rol activo asignado en la aplicación.")
            End If

            Dim tienePantallas As Boolean = Paquete.Opciones IsNot Nothing AndAlso
                                Paquete.Opciones.Any(Function(o) o IsNot Nothing AndAlso String.Equals(If(o.Tipo, String.Empty).Trim(), "PANTALLA", StringComparison.OrdinalIgnoreCase))

            If Not tienePantallas OrElse String.IsNullOrWhiteSpace(usuarioDb.RutaInicialApp) Then
                If usuarioDb.TieneOpcionesEnOtraPlataforma Then
                    Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, UsuarioIntentado, Metodo, "PlataformaNoPermitida", IdDispositivo, NombreDispositivo, Cts).ConfigureAwait(False)
                    Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Tu perfil no tiene pantallas habilitadas para este tipo de dispositivo.")
                End If

                Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, UsuarioIntentado, Metodo, "SinOpciones", IdDispositivo, NombreDispositivo, Cts).ConfigureAwait(False)
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene pantallas configuradas para esta versión de la aplicación.")
            End If

            If Not usuarioDb.IsSuperUsuario AndAlso Not usuarioDb.IsAccesoTodosDepositos AndAlso (Paquete.Depositos Is Nothing OrElse Paquete.Depositos.Count = 0) Then
                Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, UsuarioIntentado, Metodo, "SinDeposito", IdDispositivo, NombreDispositivo, Cts).ConfigureAwait(False)
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene depósitos configurados en el sistema.")
            End If

            If ActualizarHuella AndAlso usuarioDb.IdSesionHuella.HasValue AndAlso usuarioDb.IdSesionHuella.Value > 0 Then
                Await _consultaSql.ConsultaActualizarUltimoUsoHuellaAsync(Conexion, Nothing, usuarioDb.IdSesionHuella.Value, DiasVigenciaHuellaPorDefecto, Cts).ConfigureAwait(False)
            End If

            Await _consultaSql.ConsultaActualizarUltimoAccesoAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, Cts).ConfigureAwait(False)
            Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, UsuarioIntentado, Metodo, "LoginExitoso", IdDispositivo, NombreDispositivo, Cts).ConfigureAwait(False)

            _sesionUsuario.IniciarSesion(
                usuarioDb.CodigoUsuario,
                usuarioDb.LoginUsuario,
                usuarioDb.NombreCompleto,
                usuarioDb.Localidad,
                usuarioDb.IsSuperUsuario,
                usuarioDb.IsAccesoTodosDepositos,
                usuarioDb.IsHuellaActiva,
                usuarioDb.VersionPermisos,
                usuarioDb.IdRol,
                usuarioDb.ClaveRol,
                usuarioDb.NombreRol,
                usuarioDb.NivelJerarquiaRol,
                usuarioDb.ClaveOpcionInicial,
                usuarioDb.RutaInicialApp,
                Paquete.RolUsuario,
                Paquete.Opciones,
                Paquete.Depositos,
                usuarioDb.RequiereBaseLocal,
usuarioDb.RequiereAperturaCaja)

            Dim etiquetaRol As String = If(_sesionUsuario.IsSuperUsuario AndAlso String.IsNullOrWhiteSpace(_sesionUsuario.NombreRol),
                                           "Super Usuario",
                                           _sesionUsuario.NombreRol)

            _messenger.Enviar(New InicioSesionMensajeriaSesionActualizada With {
                .IsAutenticado = True,
                .CodigoUsuario = _sesionUsuario.CodigoUsuario,
                .LoginUsuario = _sesionUsuario.LoginUsuario,
                .NombreCompleto = _sesionUsuario.NombreCompleto,
                .ClaveRol = _sesionUsuario.ClaveRol,
                .NombreRol = etiquetaRol,
                .NivelJerarquiaRol = _sesionUsuario.NivelJerarquiaRol,
                .ClaveOpcionInicial = _sesionUsuario.ClaveOpcionInicial,
                .RutaInicialApp = _sesionUsuario.RutaInicialApp
            })

            Return ResultadoSql(Of ResultadoLoginPaquete).Exito(Paquete)
        End Function

        Private Async Function RegistrarAuditoriaAsync(Conexion As SqlConnection,
                                                       Transaccion As SqlTransaction,
                                                       CodigoUsuario As String,
                                                       UsuarioIntentado As String,
                                                       Metodo As String,
                                                       Resultado As String,
                                                       IdDispositivo As String,
                                                       NombreDispositivo As String,
                                                       Cts As CancellationToken) As Task
            Dim datosAuditoria As New DatosAuditoriaAcceso With {
                .CodigoUsuario = CodigoUsuario,
                .IdDispositivo = IdDispositivo,
                .Metodo = If(Metodo, String.Empty).Trim(),
                .NombreDispositivo = NombreDispositivo,
                .Resultado = If(Resultado, String.Empty).Trim(),
                .UsuarioIntentado = If(UsuarioIntentado, String.Empty).Trim()
            }
            Await _consultaSql.ConsultaRegistrarAuditoriaAsync(Conexion, Transaccion, datosAuditoria, Cts).ConfigureAwait(False)
        End Function

    End Class

End Namespace