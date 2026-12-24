Imports CoreIGVMovil.Core
Imports CoreIGVMovil.Mensajeria
Imports Microsoft.Maui
Imports Microsoft.Maui.ApplicationModel
Imports Microsoft.Maui.Controls

Namespace Logica

    Public Class AppShellViewModel
        Inherits VMBASE

        Private ReadOnly _sesionUsuario As ISesionUsuario
        Private ReadOnly _messenger As IMessenger
        Private ReadOnly _inicioSesionServicio As IInicioSesionServicio
        Private ReadOnly _plataforma As IContextoPlataforma

        Private _nombreUsuario As String = "Sin sesión"
        Public Property NombreUsuario As String
            Get
                Return _nombreUsuario
            End Get
            Set(value As String)
                SetProperty(_nombreUsuario, value, NameOf(NombreUsuario))
            End Set
        End Property

        Private _nombreRol As String = String.Empty
        Public Property NombreRol As String
            Get
                Return _nombreRol
            End Get
            Set(value As String)
                SetProperty(_nombreRol, value, NameOf(NombreRol))
            End Set
        End Property

        Private _localidad As String = String.Empty
        Public Property Localidad As String
            Get
                Return _localidad
            End Get
            Set(value As String)
                SetProperty(_localidad, value, NameOf(Localidad))
            End Set
        End Property

        Private _mostrarConsultorProductos As Boolean = False
        Public Property MostrarConsultorProductos As Boolean
            Get
                Return _mostrarConsultorProductos
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarConsultorProductos, value, NameOf(MostrarConsultorProductos))
            End Set
        End Property

        Private _mostrarInventario As Boolean = False
        Public Property MostrarInventario As Boolean
            Get
                Return _mostrarInventario
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarInventario, value, NameOf(MostrarInventario))
            End Set
        End Property

        Private _comportamientoFlyout As FlyoutBehavior = FlyoutBehavior.Disabled
        Public Property ComportamientoFlyout As FlyoutBehavior
            Get
                Return _comportamientoFlyout
            End Get
            Set(value As FlyoutBehavior)
                SetProperty(_comportamientoFlyout, value, NameOf(ComportamientoFlyout))
            End Set
        End Property

        Private _flyoutAbierto As Boolean = False
        Public Property FlyoutAbierto As Boolean
            Get
                Return _flyoutAbierto
            End Get
            Set(value As Boolean)
                SetProperty(_flyoutAbierto, value, NameOf(FlyoutAbierto))
            End Set

        End Property
        Private _mostrarVenta As Boolean = False
        Public Property MostrarVenta As Boolean
            Get
                Return _mostrarVenta
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarVenta, value, NameOf(MostrarVenta))
            End Set
        End Property

        Public ReadOnly Property ComandoCerrarSesion As RelayCommand

        Public Sub New(SesionUsuario As ISesionUsuario,
                       Messenger As IMessenger,
                       InicioSesionServicio As IInicioSesionServicio,
                       Plataforma As IContextoPlataforma)
            _sesionUsuario = SesionUsuario
            _messenger = Messenger
            _inicioSesionServicio = InicioSesionServicio
            _plataforma = Plataforma

            ComandoCerrarSesion = New RelayCommand(AddressOf EjecutarCerrarSesion)

            _messenger.Suscribir(Of InicioSesionMensajeriaSesionActualizada)(Me, AddressOf AlRecibirCambioSesion)

            If _sesionUsuario.IsAutenticado Then
                AplicarEstadoDesdeSesionActual()
            Else
                OcultarMenuPorCierreSesion()
            End If
        End Sub

        Private Sub AlRecibirCambioSesion(mensaje As InicioSesionMensajeriaSesionActualizada)
            If MainThread.IsMainThread Then
                ProcesarCambioSesion(mensaje)
            Else
                MainThread.BeginInvokeOnMainThread(Sub() ProcesarCambioSesion(mensaje))
            End If
        End Sub

        Private Sub ProcesarCambioSesion(mensaje As InicioSesionMensajeriaSesionActualizada)
            If mensaje Is Nothing OrElse Not mensaje.IsAutenticado Then
                OcultarMenuPorCierreSesion()
                Return
            End If

            AplicarEstadoDesdeSesionActual()
        End Sub

        Private Sub AplicarEstadoDesdeSesionActual()
            NombreUsuario = _sesionUsuario.NombreCompleto
            NombreRol = If(_sesionUsuario.IsSuperUsuario AndAlso String.IsNullOrWhiteSpace(_sesionUsuario.NombreRol),
                           "Super Usuario",
                           _sesionUsuario.NombreRol)
            Localidad = _sesionUsuario.Localidad

            MostrarConsultorProductos = _sesionUsuario.TieneOpcion(OpcionesApk.PantallaConsultorProductos)
            MostrarInventario = _plataforma.IsAndroid AndAlso _sesionUsuario.TieneOpcion(OpcionesApk.PantallaInventario)
            MostrarVenta = _plataforma.IsWindows AndAlso _sesionUsuario.TieneOpcion(OpcionesApk.PantallaVenta)
            ComportamientoFlyout = FlyoutBehavior.Flyout
        End Sub

        Private Sub OcultarMenuPorCierreSesion()
            NombreUsuario = "Sin sesión"
            NombreRol = String.Empty
            Localidad = String.Empty
            MostrarVenta = False
            MostrarConsultorProductos = False
            MostrarInventario = False
            FlyoutAbierto = False
            ComportamientoFlyout = FlyoutBehavior.Disabled
        End Sub

        Private Async Sub EjecutarCerrarSesion()
            _inicioSesionServicio.ServicioCerrarSesion()

            Await MainThread.InvokeOnMainThreadAsync(
                Async Function()
                    If Shell.Current IsNot Nothing Then
                        Await Shell.Current.GoToAsync("//InicioSesionView")
                    End If
                End Function)
        End Sub

        Public Sub DesuscribirMensajeria()
            _messenger.Desuscribir(Of InicioSesionMensajeriaSesionActualizada)(Me)
        End Sub

    End Class

End Namespace