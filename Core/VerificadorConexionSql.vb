Imports Microsoft.Data.SqlClient

Namespace Core
    Public Class VerificadorConexionSql
        Implements IVerificadorConexionSql

        Public Async Function ProbarConexion(CadenaConexion As String) As Task(Of ResultadoSql) Implements IVerificadorConexionSql.ProbarConexion

            Try
                Dim Constructor As New SqlConnectionStringBuilder(CadenaConexion) With {
                .ConnectTimeout = 5,
                .TrustServerCertificate = True}

                Using Conn As New SqlConnection(Constructor.ConnectionString)
                    Await Conn.OpenAsync().ConfigureAwait(False)
                    Return ResultadoSql.Exito
                End Using

            Catch ex As SqlException
                Return ResultadoSql.Fallo($"Error en la conexión en la base de datos: {ex.Message}")

            Catch ex As Exception
                Return ResultadoSql.Fallo($"Error en la red: {ex.Message}")
            End Try

        End Function
    End Class

End Namespace
