

Namespace Logica

    Public Enum EnfocarLogin
        Ninguno = 0
        TbUsuario = 1
        TbClave = 2
    End Enum


    Public Class MensajeriaEnfocarLogin
        Public ReadOnly Property Campo As EnfocarLogin

        Public Sub New(Campo As EnfocarLogin)
            Me.Campo = Campo
        End Sub

    End Class





End Namespace


