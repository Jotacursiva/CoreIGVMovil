Imports System.Windows.Input
Imports CoreIGVMovil.Core
Imports Microsoft.Maui.ApplicationModel
Imports Microsoft.Maui.Controls
Imports System.Threading.Tasks
Imports Microsoft.Maui.Devices
Namespace Logica

    Public Class LectorQrViewModels
        Inherits VMBASE

        Private _regla As Func(Of String, Boolean)
        Private _accion As Action(Of String)
        Private _yaProcesado As Boolean = False
        Private _camaraActiva As Boolean = False
        Public Property CamaraActiva As Boolean
            Get
                Return _camaraActiva
            End Get
            Set(value As Boolean)
                _camaraActiva = value
                SetProperty(_camaraActiva, value, NameOf(CamaraActiva))
            End Set
        End Property

        Public ReadOnly Property ComandoEscanear As ICommand
        Public ReadOnly Property ComandoCancelar As ICommand

        Public Sub New()
            ComandoEscanear = New Command(Of Object)(AddressOf ProcesarLectura)
            ComandoCancelar = New Command(AddressOf CancelarOperacion)
        End Sub

        Public Sub IniciarLector(AccionResultado As Action(Of String),
                                 Optional Regla As Func(Of String, Boolean) = Nothing)
            _regla = Regla
            _accion = AccionResultado
            _yaProcesado = False
            CamaraActiva = True
        End Sub

        ''' <summary>
        ''' Evalúa el código de forma síncrona y devuelve True si fue aceptado, o False si debe seguir escaneando.
        ''' </summary>
        Public Function EvaluarCodigo(CodigoLeido As String) As Boolean
            If _yaProcesado Then Return True

            If String.IsNullOrWhiteSpace(CodigoLeido) Then
                Return False
            End If

            ' Validamos la regla de negocio si existe
            If _regla IsNot Nothing Then
                If Not _regla.Invoke(CodigoLeido) Then
                    Return False ' Código rechazado por la regla
                End If
            End If

            ' Código válido: bloqueamos nuevas lecturas
            _yaProcesado = True
            CamaraActiva = False

            Try
                ' 200 milisegundos (no microsegundos) para una vibración clara y corta
                Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(200))
            Catch
                ' Ignorar si el dispositivo no tiene vibrador o permiso
            End Try
            MainThread.BeginInvokeOnMainThread(Async Sub()
                                                   ' 1. Esperamos 180ms para que la Vista apague CameraEnabled = false sin chocar con Android
                                                   Await Task.Delay(180)

                                                   ' 2. Enviamos el código válido a tu Action
                                                   _accion?.Invoke(CodigoLeido)

                                                   ' 3. Cerramos la ventana modal de forma segura
                                                   If Application.Current?.MainPage?.Navigation?.ModalStack?.Count > 0 Then
                                                       Await Application.Current.MainPage.Navigation.PopModalAsync()
                                                   End If
                                               End Sub)
            Return True
        End Function

        Private Sub ProcesarLectura(Parametro As Object)
            Dim codigo As String = TryCast(Parametro, String)
            EvaluarCodigo(codigo)
        End Sub

        Public Sub CancelarOperacion()
            If _yaProcesado Then Return

            _yaProcesado = True
            CamaraActiva = False

            MainThread.BeginInvokeOnMainThread(Async Sub()
                                                   _accion?.Invoke(String.Empty)

                                                   Await Task.Delay(100)

                                                   If Application.Current?.MainPage?.Navigation?.ModalStack?.Count > 0 Then
                                                       Await Application.Current.MainPage.Navigation.PopModalAsync()
                                                   End If
                                               End Sub)
        End Sub

        ''' <summary>
        ''' Se llama desde el evento OnDisappearing de la vista por si el usuario cierra con el botón físico Atrás.
        ''' </summary>
        Public Sub NotificarCierreForzado()
            If Not _yaProcesado Then
                _yaProcesado = True
                CamaraActiva = False
                _accion?.Invoke(String.Empty)
            End If
        End Sub

    End Class


End Namespace
