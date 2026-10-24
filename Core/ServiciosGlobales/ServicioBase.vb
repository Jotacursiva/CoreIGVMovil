Imports System.Threading
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.Core

Public MustInherit Class ServicioBase

    Private ReadOnly _fabricaConexion As IFabricaConexion

    Public Sub New(fabricaConexion As IFabricaConexion)
        _fabricaConexion = fabricaConexion
    End Sub

    ' =========================================================================
    ' 1. PARA INSERTS, UPDATES Y DELETES (Usa Conexión + Transacción)
    ' =========================================================================
    Protected Async Function ComenzarProcesoTransaccion(
        TipoBaseDatos As TipoBaseDatos,
        Operacion As Func(Of SqlConnection, SqlTransaction, Task(Of ResultadoSql)),
        Cts As CancellationToken) As Task(Of ResultadoSql)

        Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
            Await conn.OpenAsync(Cts).ConfigureAwait(False)

            Using trans = CType(Await conn.BeginTransactionAsync(Cts).ConfigureAwait(False), SqlTransaction)

                Dim resultado As ResultadoSql = Nothing
                Dim excepcionOcurrida As Exception = Nothing

                ' 1. Ejecutamos la operación y atrapamos cualquier error en la variable
                Try
                    resultado = Await Operacion(conn, trans).ConfigureAwait(False)
                Catch ex As Exception
                    ' Guardamos la excepción sin usar Await aquí adentro
                    excepcionOcurrida = ex
                End Try

                ' 2. Evaluamos los errores FUERA del Catch (donde Await sí es legal)
                If excepcionOcurrida IsNot Nothing Then
                    Await trans.RollbackAsync(Cts).ConfigureAwait(False)
                    Return ResultadoSql.Fallo($"Error transaccional: {excepcionOcurrida.Message}")
                End If

                ' 3. Si no hubo excepciones, validamos el resultado de la lógica de negocio
                If resultado IsNot Nothing AndAlso resultado.Exitoso Then
                    Await trans.CommitAsync(Cts).ConfigureAwait(False)
                    Return resultado
                Else
                    Await trans.RollbackAsync(Cts).ConfigureAwait(False)
                    Return resultado
                End If

            End Using
        End Using
    End Function

    ' =========================================================================
    ' 2. PARA SELECTS (Búsquedas rápidas sin bloquear las tablas)
    ' =========================================================================
    Protected Async Function ComenzarProcesoConsulta(Of T)(
        TipoBaseDatos As TipoBaseDatos,
        Operacion As Func(Of SqlConnection, Task(Of T)),
        Cts As CancellationToken) As Task(Of T)

        Using conn = DirectCast(_fabricaConexion.CrearConexion(TipoBaseDatos), SqlConnection)
            Await conn.OpenAsync(Cts).ConfigureAwait(False)

            ' Le prestamos la conexión limpia a tu método para que lea los datos
            Return Await Operacion(conn).ConfigureAwait(False)
        End Using
    End Function

End Class