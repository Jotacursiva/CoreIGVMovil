Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports CoreIGVMovil.SincronizacionLocalModels
Imports Microsoft.Maui.ApplicationModel
Imports CoreIGVMovil.AperturaCajaModels

Namespace Logica

    Public Class InicioSesionViewModels
        Inherits VMBASE

#Region "Propiedades Enlazadas"

        Private _usuario As String = String.Empty
        Public Property Usuario As String
            Get
                Return _usuario
            End Get
            Set(value As String)
                SetProperty(_usuario, value, NameOf(Usuario))
                ComandoIniciarSesion?.NotificarCambios()
            End Set
        End Property

        Private _clave As String = String.Empty
        Public Property Clave As String
            Get
                Return _clave
            End Get
            Set(value As String)
                SetProperty(_clave, value, NameOf(Clave))
                ComandoIniciarSesion?.NotificarCambios()
            End Set
        End Property

        Private _ocultarClave As Boolean = True
        Public Property OcultarClave As Boolean
            Get
                Return _ocultarClave
            End Get
            Set(value As Boolean)
                SetProperty(_ocultarClave, value, NameOf(OcultarClave))
                OnPropertyChanged(NameOf(TextoAlternarClave))
            End Set
        End Property

        Public ReadOnly Property TextoAlternarClave As String
            Get
                Return If(OcultarClave, "Ver", "Ocultar")
            End Get
        End Property

        Private _mensajeEstado As String = String.Empty
        Public Property MensajeEstado As String
            Get
                Return _mensajeEstado
            End Get
            Set(value As String)
                SetProperty(_mensajeEstado, value, NameOf(MensajeEstado))
                OnPropertyChanged(NameOf(TieneMensajeEstado))
            End Set
        End Property

        Public ReadOnly Property TieneMensajeEstado As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(MensajeEstado)
            End Get
        End Property

        Private _mostrarBotonHuella As Boolean = False
        Public Property MostrarBotonHuella As Boolean
            Get
                Return _mostrarBotonHuella
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarBotonHuella, value, NameOf(MostrarBotonHuella))
                ComandoIniciarSesionHuella?.NotificarCambios()
            End Set
        End Property

        Private _nombreUsuarioHuella As String = String.Empty
        Public Property NombreUsuarioHuella As String
            Get
                Return _nombreUsuarioHuella
            End Get
            Set(value As String)
                SetProperty(_nombreUsuarioHuella, value, NameOf(NombreUsuarioHuella))
                OnPropertyChanged(NameOf(TextoBotonHuella))
            End Set
        End Property

        Public ReadOnly Property TextoBotonHuella As String
            Get
                If String.IsNullOrWhiteSpace(NombreUsuarioHuella) Then
                    Return "Ingresar con Huella"
                End If
                Return $"Ingresar con Huella ({NombreUsuarioHuella})"
            End Get
        End Property

        Public ReadOnly Property SubtituloPlataforma As String
            Get
                Return If(_plataforma.IsWindows,
                          "Acceso de Escritorio",
                          "Acceso Móvil")
            End Get
        End Property

        Public ReadOnly Property EsWindows As Boolean
            Get
                Return _plataforma.IsWindows
            End Get
        End Property

        Private _textoEstadoCarga As String = "Validando acceso..."
        Public Property TextoEstadoCarga As String
            Get
                Return _textoEstadoCarga
            End Get
            Set(value As String)
                SetProperty(_textoEstadoCarga, value, NameOf(TextoEstadoCarga))
            End Set
        End Property

        Private _detalleCarga As String = String.Empty
        Public Property DetalleCarga As String
            Get
                Return _detalleCarga
            End Get
            Set(value As String)
                SetProperty(_detalleCarga, value, NameOf(DetalleCarga))
                OnPropertyChanged(NameOf(TieneDetalleCarga))
            End Set
        End Property

        Public ReadOnly Property TieneDetalleCarga As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(DetalleCarga)
            End Get
        End Property

        Private _porcentajeCarga As Double = 0
        Public Property PorcentajeCarga As Double
            Get
                Return _porcentajeCarga
            End Get
            Set(value As Double)
                Dim acotado As Double = Math.Max(0.0, Math.Min(1.0, value))
                SetProperty(_porcentajeCarga, acotado, NameOf(PorcentajeCarga))
                OnPropertyChanged(NameOf(PorcentajeCargaTexto))
            End Set
        End Property

        Public ReadOnly Property PorcentajeCargaTexto As String
            Get
                Return $"{CInt(Math.Round(PorcentajeCarga * 100.0))} %"
            End Get
        End Property

        Private _mostrarProgresoCarga As Boolean = False
        Public Property MostrarProgresoCarga As Boolean
            Get
                Return _mostrarProgresoCarga
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarProgresoCarga, value, NameOf(MostrarProgresoCarga))
            End Set
        End Property

#End Region

#Region "Campos y Comandos"

        Private ReadOnly _loginServicio As IInicioSesionServicio
        Private ReadOnly _sesion As ISesionUsuario
        Private ReadOnly _biometria As IServicioBiometrico
        Private ReadOnly _storage As IAlmacenamientoSeguro
        Private ReadOnly _plataforma As IContextoPlataforma
        Private ReadOnly _dialogService As IdialogService
        Private ReadOnly _navegacion As IServicioNavegacion
        Private ReadOnly _sincronizacionLocal As ISincronizacionLocalServicio
        Private ReadOnly _aperturaCaja As IAperturaCajaServicio

        Private _biometriaDisponibleEnEquipo As Boolean = False
        Private _inicializado As Boolean = False

        Public Property RutaDestinoPostLogin As String = "//ConsultorProductosView"

        Public ReadOnly Property ComandoIniciarSesion As RelayCommand
        Public ReadOnly Property ComandoIniciarSesionHuella As RelayCommand
        Public ReadOnly Property ComandoAlternarMostrarClave As RelayCommand
        Public ReadOnly Property ComandoCambiarUsuario As RelayCommand

#End Region

#Region "Constructor"

        Public Sub New(LoginServicio As IInicioSesionServicio,
                       Sesion As ISesionUsuario,
                       Biometria As IServicioBiometrico,
                       Storage As IAlmacenamientoSeguro,
                       Plataforma As IContextoPlataforma,
                       DialogService As IdialogService,
                       Navegacion As IServicioNavegacion,
                       SincronizacionLocal As ISincronizacionLocalServicio,
                       AperturaCaja As IAperturaCajaServicio)

            _loginServicio = LoginServicio
            _sesion = Sesion
            _biometria = Biometria
            _storage = Storage
            _plataforma = Plataforma
            _dialogService = DialogService
            _navegacion = Navegacion
            _sincronizacionLocal = SincronizacionLocal
            _aperturaCaja = AperturaCaja

            ComandoIniciarSesion = New RelayCommand(
                AddressOf EjecutarComandoIniciarSesion,
                Function() Not Busy AndAlso
                           Not String.IsNullOrWhiteSpace(Usuario) AndAlso
                           Not String.IsNullOrWhiteSpace(Clave))

            ComandoIniciarSesionHuella = New RelayCommand(
                AddressOf EjecutarComandoIniciarSesionHuella,
                Function() Not Busy AndAlso MostrarBotonHuella)

            ComandoAlternarMostrarClave = New RelayCommand(
                Sub() OcultarClave = Not OcultarClave)

            ComandoCambiarUsuario = New RelayCommand(
                AddressOf EjecutarComandoCambiarUsuario,
                Function() Not Busy)
        End Sub

#End Region

#Region "Ciclo de Vida"

        Public Async Function InicializarAsync() As Task
            MensajeEstado = String.Empty
            Clave = String.Empty
            ReiniciarIndicadorCarga()

            Try
                _biometriaDisponibleEnEquipo = Await _biometria.EstaDisponibleAsync()

                Dim tokenLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageTokenHuella)
                Dim usuarioHuellaLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUsuarioHuella)
                Dim nombreLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageNombreHuella)
                Dim ultimoUsuarioLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUltimoUsuario)

                Dim usuarioSugerido As String = If(Not String.IsNullOrWhiteSpace(ultimoUsuarioLocal),
                                                   ultimoUsuarioLocal,
                                                   usuarioHuellaLocal)

                If Not String.IsNullOrWhiteSpace(usuarioSugerido) AndAlso String.IsNullOrWhiteSpace(Usuario) Then
                    Usuario = usuarioSugerido
                End If

                Dim tieneTokenValidoLocal As Boolean =
                    _biometriaDisponibleEnEquipo AndAlso
                    Not String.IsNullOrWhiteSpace(tokenLocal)

                NombreUsuarioHuella = If(tieneTokenValidoLocal, If(nombreLocal, usuarioHuellaLocal), String.Empty)
                MostrarBotonHuella = tieneTokenValidoLocal

                If Not _inicializado AndAlso tieneTokenValidoLocal AndAlso _plataforma.IsAndroid Then
                    _inicializado = True
                    Await OrquestadorLoginHuellaAsync()
                Else
                    _inicializado = True
                End If
            Catch
                MostrarBotonHuella = False
            End Try
        End Function

#End Region

#Region "Comandos"

        Private Async Sub EjecutarComandoIniciarSesion()
            Await OrquestadorLoginClaveAsync()
        End Sub

        Private Async Sub EjecutarComandoIniciarSesionHuella()
            Await OrquestadorLoginHuellaAsync()
        End Sub

        Private Async Sub EjecutarComandoCambiarUsuario()
            Dim confirmar As Boolean = Await _dialogService.ConfirmarAsync(
                "Esto desvinculará el acceso rápido con huella en este dispositivo para ingresar con otra cuenta. ¿Deseas continuar?",
                "Cambiar de Usuario")

            If Not confirmar Then Return

            Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
            Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()

            ReiniciarIndicadorCarga("Desvinculando dispositivo...")

            Await EjecutarOrquestador(
                Async Function(Token)
                    Await _loginServicio.ServicioRevocarHuellaDispositivoAsync(idDispositivo, Usuario, nombreDispositivo, Token)
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            LimpiarCredencialesHuellaLocales()
            _storage.Eliminar(OpcionesApk.ClaveStorageUltimoUsuario)
            Usuario = String.Empty
            Clave = String.Empty
            MensajeEstado = String.Empty
            ReiniciarIndicadorCarga()
        End Sub

#End Region

#Region "Orquestadores de Autenticación"

        Private Async Function OrquestadorLoginClaveAsync() As Task
            If Busy Then Return
            MensajeEstado = String.Empty
            ReiniciarIndicadorCarga("Validando acceso...")

            Dim paqueteExitoso As ResultadoLoginPaquete = Nothing

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
                    Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()

                    Dim datos As New DatosLoginClave With {
                        .Usuario = Usuario.Trim(),
                        .Clave = Clave.Trim(),
                        .VersionApp = OpcionesApk.VersionActualApk,
                        .Plataforma = OpcionesApk.ObtenerPlataformaActual(_plataforma),
                        .IdDispositivo = idDispositivo,
                        .NombreDispositivo = nombreDispositivo
                    }

                    Dim resultado = Await _loginServicio.ServicioIniciarSesionClaveAsync(datos, Token)

                    If Not resultado.Exitoso Then
                        MensajeEstado = resultado.MensajeError
                        Return
                    End If

                    paqueteExitoso = resultado.Datos
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            If paqueteExitoso Is Nothing OrElse paqueteExitoso.Usuario Is Nothing OrElse Not _sesion.IsAutenticado Then Return

            Dim cajaOk As Boolean = Await ValidarORegistrarCajaSiCorrespondeAsync()
            If Not cajaOk Then
                Clave = String.Empty
                Return
            End If

            Dim sincronizacionOk As Boolean = Await SincronizarBaseLocalSiCorrespondeAsync()
            If Not sincronizacionOk Then
                Clave = String.Empty
                Return
            End If

            Await _storage.GuardarAsync(OpcionesApk.ClaveStorageUltimoUsuario, paqueteExitoso.Usuario.LoginUsuario)

            Dim duenoToken As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUsuarioHuella)
            If Not String.IsNullOrWhiteSpace(duenoToken) AndAlso
               Not String.Equals(duenoToken, paqueteExitoso.Usuario.LoginUsuario, StringComparison.OrdinalIgnoreCase) Then
                LimpiarCredencialesHuellaLocales()
            End If

            Await OfrecerActivarHuellaSiCorrespondeAsync(paqueteExitoso.Usuario)

            Clave = String.Empty
            Await NavegarDespuesDeLoginAsync()
        End Function

        Private Async Function OrquestadorLoginHuellaAsync() As Task
            If Busy OrElse Not MostrarBotonHuella Then Return
            MensajeEstado = String.Empty

            Dim lecturaBiometrica = Await _biometria.AutenticarAsync(
                "Iniciar Sesión",
                $"Confirma tu huella para ingresar como {NombreUsuarioHuella}")

            If Not lecturaBiometrica.IsExitoso Then
                If Not lecturaBiometrica.IsCancelado AndAlso Not String.IsNullOrWhiteSpace(lecturaBiometrica.MensajeError) Then
                    MensajeEstado = lecturaBiometrica.MensajeError
                End If
                Return
            End If

            Dim tokenPlano As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageTokenHuella)
            If String.IsNullOrWhiteSpace(tokenPlano) Then
                LimpiarCredencialesHuellaLocales()
                MensajeEstado = "No se encontró una sesión biométrica local. Ingresa con tu contraseña."
                Return
            End If

            Dim tokenHash As Byte() = SeguridadToken.CalcularSha256(tokenPlano)
            Dim paqueteExitoso As ResultadoLoginPaquete = Nothing
            Dim debeLimpiarTokenLocal As Boolean = False

            ReiniciarIndicadorCarga("Validando huella...")

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
                    Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()

                    Dim datos As New DatosLoginHuella With {
                        .TokenHash = tokenHash,
                        .VersionApp = OpcionesApk.VersionActualApk,
                        .Plataforma = OpcionesApk.ObtenerPlataformaActual(_plataforma),
                        .IdDispositivo = idDispositivo,
                        .NombreDispositivo = nombreDispositivo
                    }

                    Dim resultado = Await _loginServicio.ServicioIniciarSesionHuellaAsync(datos, Token)

                    If Not resultado.Exitoso Then
                        MensajeEstado = resultado.MensajeError
                        debeLimpiarTokenLocal = DebeRevocarTokenLocal(resultado.MensajeError)
                        Return
                    End If

                    paqueteExitoso = resultado.Datos
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            If debeLimpiarTokenLocal Then
                LimpiarCredencialesHuellaLocales()
                Return
            End If

            If paqueteExitoso Is Nothing OrElse paqueteExitoso.Usuario Is Nothing OrElse Not _sesion.IsAutenticado Then Return

            Dim cajaOk As Boolean = Await ValidarORegistrarCajaSiCorrespondeAsync()
            If Not cajaOk Then
                Clave = String.Empty
                Return
            End If

            Dim sincronizacionOk As Boolean = Await SincronizarBaseLocalSiCorrespondeAsync()
            If Not sincronizacionOk Then
                Clave = String.Empty
                Return
            End If

            Await _storage.GuardarAsync(OpcionesApk.ClaveStorageUltimoUsuario, paqueteExitoso.Usuario.LoginUsuario)
            Await NavegarDespuesDeLoginAsync()
        End Function

#End Region

#Region "Sincronización de Base Local"

        Private Async Function SincronizarBaseLocalSiCorrespondeAsync() As Task(Of Boolean)
            If Not _plataforma.IsWindows OrElse Not _sesion.RequiereBaseLocal Then
                Return True
            End If

            Dim sincronizacionExitosa As Boolean = False
            Dim errorSincronizacion As String = String.Empty

            TextoEstadoCarga = "Preparando base de datos local..."
            DetalleCarga = "Iniciando sincronización..."
            PorcentajeCarga = 0.0
            MostrarProgresoCarga = True

            Try
                Await EjecutarOrquestador(
                    Async Function(Token)
                        Dim resultadoSync = Await _sincronizacionLocal.SincronizarBaseLocalAsync(
                            Sub(progreso)
                                MainThread.BeginInvokeOnMainThread(Sub()
                                                                       TextoEstadoCarga = progreso.MensajePrincipal
                                                                       DetalleCarga = progreso.Detalle
                                                                       PorcentajeCarga = progreso.PorcentajeGlobal
                                                                   End Sub)
                            End Sub,
                            Token)

                        If resultadoSync Is Nothing OrElse Not resultadoSync.Exitoso Then
                            errorSincronizacion = If(String.IsNullOrWhiteSpace(resultadoSync?.MensajeError),
                                                     "No se pudo sincronizar la base de datos local.",
                                                     resultadoSync.MensajeError)
                            Return
                        End If

                        sincronizacionExitosa = True
                    End Function,
                    Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                    Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))
            Finally
                ReiniciarIndicadorCarga()
            End Try

            If Not sincronizacionExitosa Then
                _loginServicio.ServicioCerrarSesion()
                MensajeEstado = If(String.IsNullOrWhiteSpace(errorSincronizacion),
                                   "No se pudo sincronizar la base de datos local. Intente nuevamente.",
                                   errorSincronizacion)
                Return False
            End If

            Return True
        End Function

        Private Sub ReiniciarIndicadorCarga(Optional TextoPrincipal As String = "Validando acceso...")
            TextoEstadoCarga = TextoPrincipal
            DetalleCarga = String.Empty
            PorcentajeCarga = 0.0
            MostrarProgresoCarga = False
        End Sub

#End Region

#Region "Helpers de Huella y Navegación"
        Private Async Function ValidarORegistrarCajaSiCorrespondeAsync() As Task(Of Boolean)
            If Not _plataforma.IsWindows OrElse Not _sesion.RequiereAperturaCaja Then
                Return True
            End If

            Dim permitido As Boolean = False
            Dim mensajeErrorCaja As String = String.Empty

            ReiniciarIndicadorCarga("Verificando apertura de caja en este equipo...")

            Try
                Await EjecutarOrquestador(
            Async Function(Token)
                Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
                Dim nombreEquipo As String = _storage.ObtenerNombreDispositivo()

                Dim datosCaja As New DatosAperturaCaja With {
                    .IdDispositivo = idDispositivo,
                    .NombreEquipo = nombreEquipo,
                    .CodigoUsuario = _sesion.CodigoUsuario,
                    .LoginUsuario = _sesion.LoginUsuario,
                    .NombreUsuario = _sesion.NombreCompleto,
                    .Localidad = _sesion.Localidad,
                    .MontoInicial = 0D,
                    .Observacion = "Apertura automática al iniciar sesión"
                }

                Dim res = Await _aperturaCaja.ServicioValidarORegistrarCajaAsync(datosCaja, Token)

                If res Is Nothing OrElse Not res.Exitoso OrElse res.Datos Is Nothing Then
                    mensajeErrorCaja = If(String.IsNullOrWhiteSpace(res?.MensajeError),
                                          "No se pudo validar ni registrar la apertura de caja en este equipo.",
                                          res.MensajeError)
                    Return
                End If

                Select Case res.Datos.Estado
                    Case EstadoValidacionCaja.PermitirCajaPropia, EstadoValidacionCaja.PermitirCajaNuevaRegistrada
                        permitido = True
                    Case EstadoValidacionCaja.BloqueadaPorOtroUsuario
                        mensajeErrorCaja = res.Datos.Mensaje
                    Case Else
                        mensajeErrorCaja = "Estado de apertura de caja no reconocido."
                End Select
            End Function,
            Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
            Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))
            Finally
                ReiniciarIndicadorCarga()
            End Try

            If Not permitido Then
                _loginServicio.ServicioCerrarSesion()
                MensajeEstado = If(String.IsNullOrWhiteSpace(mensajeErrorCaja),
                           "No se permitió el acceso por restricción de caja en este equipo.",
                           mensajeErrorCaja)
                Return False
            End If

            Return True
        End Function

        Private Function DebeRevocarTokenLocal(mensajeError As String) As Boolean
            If String.IsNullOrWhiteSpace(mensajeError) Then Return False
            Dim texto As String = mensajeError.Trim()
            Return texto.IndexOf("no es válida", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   texto.IndexOf("ha expirado", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   texto.IndexOf("no está habilitado", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   texto.IndexOf("no se encuentra activo", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        Private Async Function OfrecerActivarHuellaSiCorrespondeAsync(usr As UsuarioLoginDb) As Task
            If Not _biometriaDisponibleEnEquipo OrElse Not usr.IsHuellaActiva Then Return

            Dim tokenActual As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageTokenHuella)
            Dim usuarioActualToken As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUsuarioHuella)

            If Not String.IsNullOrWhiteSpace(tokenActual) AndAlso
               String.Equals(usuarioActualToken, usr.LoginUsuario, StringComparison.OrdinalIgnoreCase) Then
                Return
            End If

            Dim deseaActivar As Boolean = Await _dialogService.ConfirmarAsync(
                "¿Deseas activar el ingreso rápido con huella digital en este dispositivo para tus próximos accesos?",
                "Activar Huella Digital")

            If Not deseaActivar Then Return

            Dim lectura = Await _biometria.AutenticarAsync(
                "Vincular Huella Digital",
                "Coloca tu dedo en el sensor para habilitar el acceso rápido")

            If Not lectura.IsExitoso Then Return

            Dim parToken = SeguridadToken.GenerarTokenHuella()
            Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
            Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()
            Dim registradoEnSql As Boolean = False

            ReiniciarIndicadorCarga("Activando acceso por huella...")

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim datosHuella As New DatosRegistrarHuella With {
                        .CodigoUsuario = usr.CodigoUsuario,
                        .IdDispositivo = idDispositivo,
                        .NombreDispositivo = nombreDispositivo,
                        .TokenHash = parToken.TokenHash,
                        .DiasVigencia = 30
                    }

                    Dim res = Await _loginServicio.ServicioActivarHuellaDispositivoAsync(datosHuella, Token)
                    registradoEnSql = res.Exitoso
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            If registradoEnSql Then
                Await _storage.GuardarAsync(OpcionesApk.ClaveStorageTokenHuella, parToken.TokenPlano)
                Await _storage.GuardarAsync(OpcionesApk.ClaveStorageUsuarioHuella, usr.LoginUsuario)
                Await _storage.GuardarAsync(OpcionesApk.ClaveStorageNombreHuella, usr.NombreCompleto)
                NombreUsuarioHuella = usr.NombreCompleto
                MostrarBotonHuella = True
            End If
        End Function

        Private Sub LimpiarCredencialesHuellaLocales()
            _storage.Eliminar(OpcionesApk.ClaveStorageTokenHuella)
            _storage.Eliminar(OpcionesApk.ClaveStorageUsuarioHuella)
            _storage.Eliminar(OpcionesApk.ClaveStorageNombreHuella)
            MostrarBotonHuella = False
            NombreUsuarioHuella = String.Empty
        End Sub

        Private Function ResolverRutaPostLogin() As String
            Dim rutaDinamica As String = If(_sesion.RutaInicialApp, String.Empty).Trim()

            If String.IsNullOrWhiteSpace(rutaDinamica) Then
                Return RutaDestinoPostLogin
            End If

            If rutaDinamica.StartsWith("//", StringComparison.Ordinal) OrElse rutaDinamica.StartsWith("/", StringComparison.Ordinal) Then
                Return rutaDinamica
            End If

            Return $"//{rutaDinamica}"
        End Function

        Private Async Function NavegarDespuesDeLoginAsync() As Task
            Dim rutaDestino As String = ResolverRutaPostLogin()

            Await MainThread.InvokeOnMainThreadAsync(
                Async Function()
                    If Microsoft.Maui.Controls.Shell.Current IsNot Nothing Then
                        Await Microsoft.Maui.Controls.Shell.Current.GoToAsync(rutaDestino)
                    End If
                End Function)
        End Function

#End Region

    End Class

End Namespace