Imports System.Runtime.CompilerServices

Namespace Core

    Public Module CompletarCero

        <Extension()>
        Public Function CompletarCeros(Texto As String, Longitud As Integer) As String
            If String.IsNullOrWhiteSpace(Texto) Then Return String.Empty
            Dim TextoLimpio As String = Texto.Trim()
            If TextoLimpio.Length < Longitud AndAlso TextoLimpio.All(AddressOf Char.IsDigit) Then
                Return TextoLimpio.PadLeft(Longitud, "0"c)

            End If
            Return TextoLimpio
        End Function
    End Module




End Namespace
