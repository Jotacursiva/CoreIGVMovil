
Namespace Core

    Public Class ResultadoBiometria

        Public Property IsExitoso As Boolean = False 'Si el sensor da exitoso
        Public Property IsCancelado As Boolean = False 'Si fue cancelado por el usuario
        Public Property MensajeError As String = String.Empty 'Para notificar cualquier error


    End Class

    Public Interface IServicioBiometrico

        Function EstaDisponibleAsync() As Task(Of Boolean)

        Function AutenticarAsync(Titulo As String, Subtitulo As String) As Task(Of ResultadoBiometria)


    End Interface



End Namespace


