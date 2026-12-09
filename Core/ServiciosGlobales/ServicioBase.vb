Imports System.Threading
Imports Microsoft.Data.SqlClient

Namespace Core

    Public MustInherit Class ServicioBase

        Private ReadOnly _fabricaConexion As IFabricaConexion

        Public Sub New(fabricaConexion As IFabricaConexion)
            _fabricaConexion = fabricaConexion
        End Sub

        ' =========================================================================
        ' 1. TRANSACCIONES SIN DATOS DE RETORNO (INSERTS, UPDATES, DELETES -> ResultadoSql)
        ' =========================================================================
        Protected Async Function ComenzarProcesoTransaccion(
            TipoBaseDatos As TipoBaseDatos,
            Operacion As Func(Of SqlConnection, SqlTransaction, Task(Of ResultadoSql)),
            Cts As CancellationToken) As Task(Of ResultadoSql)

            Try
                Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
                    Await conn.OpenAsync(Cts).ConfigureAwait(False)

                    Using trans = CType(Await conn.BeginTransactionAsync(Cts).ConfigureAwait(False), SqlTransaction)
                        Dim resultado As ResultadoSql = Nothing
                        Dim excepcionOcurrida As Exception = Nothing

                        Try
                            resultado = Await Operacion(conn, trans).ConfigureAwait(False)
                        Catch ex As Exception
                            excepcionOcurrida = ex
                        End Try

                        If excepcionOcurrida IsNot Nothing Then
                            Await TryRollbackAsync(trans).ConfigureAwait(False)

                            If TypeOf excepcionOcurrida Is OperationCanceledException Then
                                Return ResultadoSql.Fallo("La operación fue cancelada por el usuario.")
                            End If

                            Return ResultadoSql.Fallo($"Error transaccional: {excepcionOcurrida.Message}")
                        End If

                        If resultado IsNot Nothing AndAlso resultado.Exitoso Then
                            Await trans.CommitAsync(CancellationToken.None).ConfigureAwait(False)
                            Return resultado
                        Else
                            Await TryRollbackAsync(trans).ConfigureAwait(False)
                            Return If(resultado, ResultadoSql.Fallo("La operación transaccional no devolvió resultado."))
                        End If
                    End Using
                End Using

            Catch ex As SqlException
                Return ResultadoSql.Fallo($"Error de conexión con la base de datos: {ex.Message}")
            Catch ex As OperationCanceledException
                Return ResultadoSql.Fallo("La operación fue cancelada por el usuario.")
            Catch ex As Exception
                Return ResultadoSql.Fallo($"Error inesperado: {ex.Message}")
            End Try
        End Function

        ' =========================================================================
        ' 2. TRANSACCIONES CON DATOS DE RETORNO (ESCRITURAS QUE DEVUELVEN DATOS -> ResultadoSql(Of T))
        ' =========================================================================
        Protected Async Function ComenzarProcesoTransaccion(Of T)(
            TipoBaseDatos As TipoBaseDatos,
            Operacion As Func(Of SqlConnection, SqlTransaction, Task(Of ResultadoSql(Of T))),
            Cts As CancellationToken) As Task(Of ResultadoSql(Of T))

            Try
                Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
                    Await conn.OpenAsync(Cts).ConfigureAwait(False)

                    Using trans = CType(Await conn.BeginTransactionAsync(Cts).ConfigureAwait(False), SqlTransaction)
                        Dim resultado As ResultadoSql(Of T) = Nothing
                        Dim excepcionOcurrida As Exception = Nothing

                        Try
                            resultado = Await Operacion(conn, trans).ConfigureAwait(False)
                        Catch ex As Exception
                            excepcionOcurrida = ex
                        End Try

                        If excepcionOcurrida IsNot Nothing Then
                            Await TryRollbackAsync(trans).ConfigureAwait(False)

                            If TypeOf excepcionOcurrida Is OperationCanceledException Then
                                Return ResultadoSql(Of T).Fallo("La operación fue cancelada por el usuario.")
                            End If

                            Return ResultadoSql(Of T).Fallo($"Error transaccional: {excepcionOcurrida.Message}")
                        End If

                        If resultado IsNot Nothing AndAlso resultado.Exitoso Then
                            Await trans.CommitAsync(CancellationToken.None).ConfigureAwait(False)
                            Return resultado
                        Else
                            Await TryRollbackAsync(trans).ConfigureAwait(False)
                            Return If(resultado, ResultadoSql(Of T).Fallo("La operación transaccional no devolvió resultado."))
                        End If
                    End Using
                End Using

            Catch ex As SqlException
                Return ResultadoSql(Of T).Fallo($"Error de conexión con la base de datos: {ex.Message}")
            Catch ex As OperationCanceledException
                Return ResultadoSql(Of T).Fallo("La operación fue cancelada por el usuario.")
            Catch ex As Exception
                Return ResultadoSql(Of T).Fallo($"Error inesperado: {ex.Message}")
            End Try
        End Function

        ' =========================================================================
        ' 3. CONSULTAS CON DATOS DE RETORNO (SELECTS -> ResultadoSql(Of T))
        ' =========================================================================
        Protected Async Function ComenzarProcesoConsulta(Of T)(
            TipoBaseDatos As TipoBaseDatos,
            Operacion As Func(Of SqlConnection, Task(Of ResultadoSql(Of T))),
            Cts As CancellationToken) As Task(Of ResultadoSql(Of T))

            Try
                Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
                    Await conn.OpenAsync(Cts).ConfigureAwait(False)
                    Return Await Operacion(conn).ConfigureAwait(False)
                End Using

            Catch ex As SqlException
                Return ResultadoSql(Of T).Fallo($"No se pudo conectar con la base de datos: {ex.Message}")
            Catch ex As OperationCanceledException
                Return ResultadoSql(Of T).Fallo("La operación fue cancelada por el usuario.")
            Catch ex As Exception
                Return ResultadoSql(Of T).Fallo($"Error inesperado: {ex.Message}")
            End Try
        End Function

        ' =========================================================================
        ' 4. CONSULTAS U OPERACIONES SIN DATOS DE RETORNO (SIN TRANSACCIÓN -> ResultadoSql)
        ' =========================================================================
        Protected Async Function ComenzarProcesoConsulta(
            TipoBaseDatos As TipoBaseDatos,
            Operacion As Func(Of SqlConnection, Task(Of ResultadoSql)),
            Cts As CancellationToken) As Task(Of ResultadoSql)

            Try
                Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
                    Await conn.OpenAsync(Cts).ConfigureAwait(False)
                    Return Await Operacion(conn).ConfigureAwait(False)
                End Using

            Catch ex As SqlException
                Return ResultadoSql.Fallo($"No se pudo conectar con la base de datos: {ex.Message}")
            Catch ex As OperationCanceledException
                Return ResultadoSql.Fallo("La operación fue cancelada por el usuario.")
            Catch ex As Exception
                Return ResultadoSql.Fallo($"Error inesperado: {ex.Message}")
            End Try
        End Function

        ' =========================================================================
        ' HELPER INTERNO: ROLLBACK SEGURO SI LA CONEXIÓN SE CORTÓ
        ' =========================================================================
        Private Shared Async Function TryRollbackAsync(trans As SqlTransaction) As Task
            If trans Is Nothing OrElse trans.Connection Is Nothing Then Return

            Try
                Await trans.RollbackAsync(CancellationToken.None).ConfigureAwait(False)
            Catch
                ' Si el socket se desconectó, SQL Server revierte automáticamente la transacción al cerrarse la conexión.
            End Try
        End Function

    End Class

End Namespace