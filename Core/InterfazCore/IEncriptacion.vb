Namespace Core
    Public Interface IEncriptacion

        Function EncriptarContraseña(Clave As String) As String

        Function VerificarContraseña(ClavePlana As String, ClaveEncriptada As String) As Boolean



    End Interface

End Namespace

