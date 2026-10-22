Namespace Core
    Public Interface IVerificadorConexionSql

        Function ProbarConexion(CadenaConexion As String) As Task(Of ResultadoSql)
    End Interface

End Namespace
