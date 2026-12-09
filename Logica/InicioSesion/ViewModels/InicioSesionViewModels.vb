
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports Microsoft.Maui.ApplicationModel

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
                          "Acceso de Escritorio — Inventario y Operaciones",
                          "Acceso Móvil — Almacén y Consultas")
            End Get
        End Property

        Public ReadOnly Property EsWindows As Boolean
            Get
                Return _plataforma.IsWindows
            End Get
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

        Private _biometriaDisponibleEnEquipo As Boolean = False
        Private _inicializado As Boolean = False

        ''' <summary>
        ''' Callback opcional o ruta de destino tras autenticarse correctamente.
        ''' Puedes ajustarla a tu menú dinámico cuando lo creemos.
        ''' </summary>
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
                       Navegacion As IServicioNavegacion)

            _loginServicio = LoginServicio
            _sesion = Sesion
            _biometria = Biometria
            _storage = Storage
            _plataforma = Plataforma
            _dialogService = DialogService
            _navegacion = Navegacion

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

#Region "Ciclo de Vida (Llamar desde OnAppearing de LoginView)"

        Public Async Function InicializarAsync() As Task
            MensajeEstado = String.Empty
            Clave = String.Empty

            Try
                _biometriaDisponibleEnEquipo = Await _biometria.EstaDisponibleAsync()

                Dim tokenLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageTokenHuella)
                Dim usuarioLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUsuarioHuella)
                Dim nombreLocal As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageNombreHuella)

                ' Precargamos el último usuario que inició sesión en este equipo para ahorrar tecleo
                If Not String.IsNullOrWhiteSpace(usuarioLocal) AndAlso String.IsNullOrWhiteSpace(Usuario) Then
                    Usuario = usuarioLocal
                End If

                Dim tieneTokenValidoLocal As Boolean =
                    _biometriaDisponibleEnEquipo AndAlso
                    Not String.IsNullOrWhiteSpace(tokenLocal)

                NombreUsuarioHuella = If(tieneTokenValidoLocal, If(nombreLocal, usuarioLocal), String.Empty)
                MostrarBotonHuella = tieneTokenValidoLocal

                ' Si es la primera aparición de la pantalla en Android y ya tiene huella configurada,
                ' podemos lanzar el lector automáticamente para entrar en 1 segundo.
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

            Await EjecutarOrquestador(
                Async Function(Token)
                    Await _loginServicio.ServicioRevocarHuellaDispositivoAsync(idDispositivo, Usuario, nombreDispositivo, Token)
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            LimpiarCredencialesHuellaLocales()
            Usuario = String.Empty
            Clave = String.Empty
            MensajeEstado = String.Empty
        End Sub

#End Region

#Region "Orquestadores de Autenticación"

        Private Async Function OrquestadorLoginClaveAsync() As Task
            If Busy Then Return
            MensajeEstado = String.Empty

            Dim paqueteExitoso As ResultadoLoginPaquete = Nothing

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
                    Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()

                    Dim datos As New DatosLoginClave With {
                        .Usuario = Usuario.Trim(),
                        .Clave = Clave.Trim(),
                        .VersionApp = OpcionesApk.VersionActualApk,
                        .idDispositivo = idDispositivo,
                        .nombreDispositivo = nombreDispositivo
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

            If paqueteExitoso Is Nothing OrElse paqueteExitoso.Usuario Is Nothing Then Return

            ' 1. Guardamos la sesión en memoria
            CargarSesionEnMemoria(paqueteExitoso)

            ' 2. Recordamos el último usuario solo para autocompletar el Entry (NO tocar ClaveStorageUsuarioHuella aquí)
            Await _storage.GuardarAsync(OpcionesApk.ClaveStorageUltimoUsuario, paqueteExitoso.Usuario.LoginUsuario)

            ' 3. Si había una huella guardada de OTRO usuario, limpiamos las credenciales locales de huella
            Dim duenoToken As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageUsuarioHuella)
            If Not String.IsNullOrWhiteSpace(duenoToken) AndAlso
   Not String.Equals(duenoToken, paqueteExitoso.Usuario.LoginUsuario, StringComparison.OrdinalIgnoreCase) Then
                LimpiarCredencialesHuellaLocales()
            End If

            ' 4. Ahora sí ofrecemos activar huella si corresponde
            Await OfrecerActivarHuellaSiCorrespondeAsync(paqueteExitoso.Usuario)
            ' 5. Limpiamos clave de memoria y navegamos a la pantalla principal
            Clave = String.Empty
            Await NavegarDespuesDeLoginAsync()
        End Function

        Private Async Function OrquestadorLoginHuellaAsync() As Task
            If Busy OrElse Not MostrarBotonHuella Then Return
            MensajeEstado = String.Empty

            ' 1. Verificación biométrica local en el sensor del dispositivo
            Dim lecturaBiometrica = Await _biometria.AutenticarAsync(
                "Iniciar Sesión",
                $"Confirma tu huella para ingresar como {NombreUsuarioHuella}")

            If Not lecturaBiometrica.IsExitoso Then
                If Not lecturaBiometrica.IsCancelado AndAlso Not String.IsNullOrWhiteSpace(lecturaBiometrica.MensajeError) Then
                    MensajeEstado = lecturaBiometrica.MensajeError
                End If
                Return
            End If

            ' 2. Recuperamos el token cifrado del Keystore y calculamos su SHA-256 en memoria
            Dim tokenPlano As String = Await _storage.ObtenerAsync(OpcionesApk.ClaveStorageTokenHuella)
            If String.IsNullOrWhiteSpace(tokenPlano) Then
                LimpiarCredencialesHuellaLocales()
                MensajeEstado = "No se encontró una sesión biométrica local. Ingresa con tu contraseña."
                Return
            End If

            Dim tokenHash As Byte() = SeguridadToken.CalcularSha256(tokenPlano)
            Dim paqueteExitoso As ResultadoLoginPaquete = Nothing
            Dim debeLimpiarTokenLocal As Boolean = False

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
                    Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()

                    Dim datos As New DatosLoginHuella With {
                        .tokenHash = tokenHash,
                        .VersionApp = OpcionesApk.VersionActualApk,
                        .idDispositivo = idDispositivo,
                        .nombreDispositivo = nombreDispositivo
                    }

                    Dim resultado = Await _loginServicio.ServicioIniciarSesionHuellaAsync(datos, Token)

                    If Not resultado.Exitoso Then
                        MensajeEstado = resultado.MensajeError
                        ' Esto borra el token aunque el fallo haya sido un timeout de red o caída momentánea de SQL
                        debeLimpiarTokenLocal = True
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

            If paqueteExitoso Is Nothing OrElse paqueteExitoso.Usuario Is Nothing Then Return

            CargarSesionEnMemoria(paqueteExitoso)
            Await NavegarDespuesDeLoginAsync()
        End Function

#End Region

#Region "Helpers de Sesión, Huella y Navegación"

        Private Sub CargarSesionEnMemoria(paquete As ResultadoLoginPaquete)
            Dim u = paquete.Usuario
            _sesion.IniciarSesion(
                CodigoUsuario:=u.CodigoUsuario,
                LoginUsuario:=u.LoginUsuario,
                NombreCompleto:=u.NombreCompleto,
                Localidad:=u.Localidad,
                IsSuperUsuario:=u.IsSuperUsuario,
                IsAccesoTodosDepositos:=u.IsAccesoTodosDepositos,
                IsHuellaActiva:=u.IsHuellaActiva,
                VersionPermisos:=u.VersionPermisos,
                Opciones:=paquete.Opciones,
                Depositos:=paquete.Depositos)
        End Sub

        Private Async Function OfrecerActivarHuellaSiCorrespondeAsync(usr As UsuarioLoginDb) As Task
            If Not _biometriaDisponibleEnEquipo OrElse Not usr.IsHuellaActiva Then Return

            ' Si ya existe un token guardado para ESTE mismo usuario en este equipo, no volvemos a preguntar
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

            ' Confirmamos una lectura de huella antes de emitir el token definitivo
            Dim lectura = Await _biometria.AutenticarAsync(
                "Vincular Huella Digital",
                "Coloca tu dedo en el sensor para habilitar el acceso rápido")

            If Not lectura.IsExitoso Then Return

            Dim parToken = SeguridadToken.GenerarTokenHuella()
            Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
            Dim nombreDispositivo As String = _storage.ObtenerNombreDispositivo()
            Dim registradoEnSql As Boolean = False

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim datosHuella As New DatosRegistrarHuella With {
                        .CodigoUsuario = usr.CodigoUsuario,
                        .idDispositivo = idDispositivo,
                        .nombreDispositivo = nombreDispositivo,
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
            _storage.Eliminar(OpcionesApk.ClaveStorageNombreHuella)
            MostrarBotonHuella = False
            NombreUsuarioHuella = String.Empty
        End Sub

        Private Async Function NavegarDespuesDeLoginAsync() As Task
            ' Reemplaza esta línea si tu IServicioNavegacion tiene un método específico como IrARutaRaizAsync(RutaDestinoPostLogin)
            Await MainThread.InvokeOnMainThreadAsync(
                Async Function()
                    If Microsoft.Maui.Controls.Shell.Current IsNot Nothing Then
                        Await Microsoft.Maui.Controls.Shell.Current.GoToAsync(RutaDestinoPostLogin)
                    End If
                End Function)
        End Function

#End Region


    End Class




End Namespace


