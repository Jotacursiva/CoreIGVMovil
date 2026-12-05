Imports System.Security.Cryptography
Imports System.Text

Namespace Core
    Public NotInheritable Class SeguridadToken

        Private Sub New()

        End Sub


        Public Shared Function GenerarTokenHuella() As (TokenPlano As String, TokenHash As Byte())
            Dim BytesAleatorios As Byte() = RandomNumberGenerator.GetBytes(32)
            Dim TokenPlano As String = Convert.ToBase64String(BytesAleatorios)
            Dim TokenHash As Byte() = CalcularSha256(TokenPlano)
            Return (TokenPlano, TokenHash)

        End Function

        Public Shared Function CalcularSha256(TextoPlano As String) As Byte()
            If String.IsNullOrEmpty(TextoPlano) Then Return Array.Empty(Of Byte)()
            Return SHA256.HashData(Encoding.UTF8.GetBytes(TextoPlano))


        End Function


    End Class


End Namespace


