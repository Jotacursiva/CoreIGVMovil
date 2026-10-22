Namespace Core
    Public Interface IEncriptacionSql
        Function EncriptarTexto(Clave As String) As String
        Function DesencriptarTexto(ClaveBase64 As String) As String

    End Interface

End Namespace

