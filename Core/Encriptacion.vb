Imports BCrypt.Net
Namespace Core

    Public Class Encriptacion
        Implements IEncriptacion

        Public Function EncriptarContraseña(Clave As String) As String Implements IEncriptacion.EncriptarContraseña
            Return BCrypt.Net.BCrypt.HashPassword(Clave)
        End Function

        Public Function VerificarContraseña(ClavePlana As String, ClaveEncriptada As String) As Boolean Implements IEncriptacion.VerificarContraseña
            Try
                Return BCrypt.Net.BCrypt.Verify(ClavePlana, ClaveEncriptada)
            Catch ex As Exception
                Return False
            End Try
        End Function
    End Class

End Namespace
