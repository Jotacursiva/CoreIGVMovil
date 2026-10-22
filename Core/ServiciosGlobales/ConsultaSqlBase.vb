Imports Microsoft.Data.SqlClient

Namespace Core
    Public MustInherit Class ConsultaSqlBase
        Protected Async Function EjecutarConsultaAsync(Of T)(Operacion As Func(Of Task(Of ResultadoSql(Of T)))) As Task(Of ResultadoSql(Of T))
            Try

                Return Await Operacion().ConfigureAwait(False)



            Catch Ex As SqlException
                Return ResultadoSql(Of T).Fallo($"Ocurrió un error de conexión con la base de datos. {Ex.Message}")

            Catch Ex As OperationCanceledException
                Return ResultadoSql(Of T).Fallo("La operación fue cancelada por el usuario.")

            Catch ex As Exception
                Return ResultadoSql(Of T).Fallo($"Ocurrió un error interno: {ex.Message}")
            End Try

        End Function

        Protected Async Function EjecutarConsultaAsync(Operacion As Func(Of Task(Of ResultadoSql))) As Task(Of ResultadoSql)
            Try

                Return Await Operacion().ConfigureAwait(False)



            Catch Ex As SqlException
                Return ResultadoSql.Fallo($"Ocurrió un error de conexión con la base de datos. {Ex.Message}")

            Catch Ex As OperationCanceledException
                Return ResultadoSql.Fallo("La operación fue cancelada por el usuario.")

            Catch ex As Exception
                Return ResultadoSql.Fallo($"Ocurrió un error interno: {ex.Message}")
            End Try

        End Function

    End Class


End Namespace
