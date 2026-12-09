
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports Microsoft.Data.SqlClient

Namespace Logica



    Public Class InicioSesionServicio
        Inherits ServicioBase
        Implements IInicioSesionServicio
        Private ReadOnly _consultaSql As IInicioSesionConsultaSql
        Public Sub New(FabricaConexion As IFabricaConexion, ConsultaSql As IInicioSesionConsultaSql)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
        End Sub

        Public Async Function ServicioIniciarSesionClaveAsync(Datos As DatosLoginClave, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionClaveAsync
            If Datos Is Nothing OrElse String.IsNullOrWhiteSpace(Datos.Usuario) OrElse String.IsNullOrWhiteSpace(Datos.Clave) Then
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Debe ingresar usuario y contraseña.")
            End If
            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Dim ResultadoConsulta = Await _consultaSql.ConsultaBuscarUsuarioPorLoginAsync(Conexion, Nothing, Datos.Usuario, Datos.VersionApp, Cts)

                                                                              If ResultadoConsulta Is Nothing OrElse Not ResultadoConsulta.Exitoso OrElse ResultadoConsulta.Datos Is Nothing OrElse ResultadoConsulta.Datos.Usuario Is Nothing Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, Nothing, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "Usuario_no_Existe", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo(If(ResultadoConsulta?.MensajeError, "No se pudo consultar el usuario."))
                                                                              End If

                                                                              Dim UsuarioDb = ResultadoConsulta.Datos.Usuario
                                                                              If Not UsuarioDb.IsActivoErp Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "UsuarioInactivo", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en el sistema")
                                                                              End If

                                                                              If Not UsuarioDb.IsActivoApk OrElse Not UsuarioDb.TienePerfilApk Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "InactivoApk", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no se encuentra activo en la aplicacion")
                                                                              End If

                                                                              If Not String.Equals(Datos.Clave.Trim(), UsuarioDb.ClaveErp.Trim, StringComparison.Ordinal) Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "ClaveInvalida", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("Usuario o Clave incorrectos.")
                                                                              End If

                                                                              If ResultadoConsulta.Datos.Opciones Is Nothing OrElse ResultadoConsulta.Datos.Opciones.Count = 0 Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "SinOpciones", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene opciones configurada en el sistema")
                                                                              End If

                                                                              If Not UsuarioDb.IsSuperUsuario AndAlso Not UsuarioDb.IsAccesoTodosDepositos AndAlso (ResultadoConsulta.Datos.Depositos Is Nothing OrElse ResultadoConsulta.Datos.Depositos.Count = 0) Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "SinDeposito", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene depositos configurada en el sistema")
                                                                              End If

                                                                              UsuarioDb.ClaveErp = String.Empty
                                                                              Await RegistrarAuditoriaAsync(Conexion, Nothing, UsuarioDb.CodigoUsuario, Datos.Usuario.Trim(), MetodoSesion.CLAVE, "LoginExitoso", Datos.IdDispositivo, Datos.NombreDispositivo, Cts)
                                                                              Return ResultadoSql(Of ResultadoLoginPaquete).Exito(ResultadoConsulta.Datos)
                                                                          End Function,
                                                 Cts)
        End Function

        Public Async Function ServicioIniciarSesionHuellaAsync(Datos As DatosLoginHuella, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionHuellaAsync
            If Datos Is Nothing OrElse Datos.TokenHash Is Nothing OrElse Datos.TokenHash.Length = 0 OrElse String.IsNullOrWhiteSpace(Datos.IdDispositivo) Then
                Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("No se pudo validar la autenticación biométrica en el dispositivo.")
            End If

            Dim idDispositivo As String = Datos.IdDispositivo.Trim()
            Dim nombreDispositivo As String = If(String.IsNullOrWhiteSpace(Datos.NombreDispositivo), String.Empty, Datos.NombreDispositivo.Trim())

            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Dim resultadoConsulta = Await _consultaSql.ConsultaBuscarUsuarioPorHuellaAsync(Conexion, Nothing, Datos.TokenHash, idDispositivo, Datos.VersionApp, Cts).ConfigureAwait(False)

                                                                              If resultadoConsulta Is Nothing OrElse Not resultadoConsulta.Exitoso OrElse resultadoConsulta.Datos Is Nothing OrElse resultadoConsulta.Datos.Usuario Is Nothing Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, Nothing, String.Empty, MetodoSesion.HUELLA, "HuellaNoValidaOExpirada", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo(If(String.IsNullOrWhiteSpace(resultadoConsulta?.MensajeError), "La sesión por huella no es válida o ha expirado. Inicie sesión con su contraseña.", resultadoConsulta.MensajeError))
                                                                              End If

                                                                              Dim usuarioDb = resultadoConsulta.Datos.Usuario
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

                                                                              If resultadoConsulta.Datos.Opciones Is Nothing OrElse resultadoConsulta.Datos.Opciones.Count = 0 Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "SinOpciones", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene opciones configuradas en el sistema.")
                                                                              End If

                                                                              If Not usuarioDb.IsSuperUsuario AndAlso Not usuarioDb.IsAccesoTodosDepositos AndAlso (resultadoConsulta.Datos.Depositos Is Nothing OrElse resultadoConsulta.Datos.Depositos.Count = 0) Then
                                                                                  Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "SinDeposito", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)
                                                                                  Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene depósitos configurados en el sistema.")
                                                                              End If

                                                                              Const diasVigenciaHuella As Integer = 30
                                                                              Await _consultaSql.ConsultaActualizarUltimoUsoHuellaAsync(Conexion, Nothing, usuarioDb.IdSesionHuella.Value, diasVigenciaHuella, Cts).ConfigureAwait(False)

                                                                              usuarioDb.ClaveErp = String.Empty
                                                                              Await RegistrarAuditoriaAsync(Conexion, Nothing, usuarioDb.CodigoUsuario, refUsuario, MetodoSesion.HUELLA, "LoginExitoso", idDispositivo, nombreDispositivo, Cts).ConfigureAwait(False)

                                                                              Return ResultadoSql(Of ResultadoLoginPaquete).Exito(resultadoConsulta.Datos)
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

        Private Async Function RegistrarAuditoriaAsync(Conexion As SqlConnection,
                                                       Transaccion As SqlTransaction,
                                                       CodigoUsuario As String,
                                                       UsuarioIntentado As String,
                                                       Metodo As String,
                                                       Resultado As String,
                                                       IdDispositivo As String,
                                                       NombreDispositivo As String,
                                                       Cts As CancellationToken) As Task
            Dim DatosAuditoria As New DatosAuditoriaAcceso With {
                .CodigoUsuario = CodigoUsuario,
                .IdDispositivo = IdDispositivo,
                .Metodo = Metodo.ToString(),
                .NombreDispositivo = NombreDispositivo,
                .Resultado = Resultado,
                .UsuarioIntentado = UsuarioIntentado}
            Await _consultaSql.ConsultaRegistrarAuditoriaAsync(Conexion, Transaccion, DatosAuditoria, Cts)

        End Function






    End Class




End Namespace

