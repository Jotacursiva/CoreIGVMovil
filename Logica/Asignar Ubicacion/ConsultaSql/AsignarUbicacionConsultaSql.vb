Imports System.Threading
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.AsignarUbicacionModels
Imports Dapper
Imports System.Data
Public Class AsignarUbicacionConsultaSql
    Inherits ConsultaSqlBase
    Implements IAsignarUbicacionConsultaSql

    Public Function ConsultaBuscarDeposito(Conn As SqlConnection,
                                                 Transaccion As SqlTransaction,
                                                 Datos As DatosBuscarDeposito, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarDeposito

        Return EjecutarConsultaAsync(Of ResultadoBuscarDeposito)(Async Function()
                                                                     Dim Consulta As String = "dbo.ConsultaBuscarDeposito"
                                                                     Dim Comando = New CommandDefinition(Consulta, New With {Datos.CodigoDeposito},
Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                     Dim Resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoBuscarDeposito)(Comando).ConfigureAwait(False)
                                                                     If Resultado Is Nothing Then
                                                                         Return ResultadoSql(Of ResultadoBuscarDeposito).Fallo("Depósito no encontrado")
                                                                     End If
                                                                     Return ResultadoSql(Of ResultadoBuscarDeposito).Exito(Resultado)

                                                                 End Function)

    End Function
    Public Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                         Transaccion As SqlTransaction,
                                         Datos As DatosBuscarCodigo,
                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarCodigo

        Return EjecutarConsultaAsync(Of ResultadoBuscarCodigo)(Async Function()
                                                                   Dim Consulta As String = "dbo.ConsultaBuscarCodigoUnitario"
                                                                   Dim Comando = New CommandDefinition(Consulta, New With {Datos.CodigoProducto},
Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                   Dim resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoBuscarCodigo)(Comando).ConfigureAwait(False)
                                                                   If resultado Is Nothing Then
                                                                       Return ResultadoSql(Of ResultadoBuscarCodigo).Fallo("Codigo no encontrado en la base de datos")
                                                                   End If
                                                                   Return ResultadoSql(Of ResultadoBuscarCodigo).Exito(resultado)

                                                               End Function)

    End Function

    Public Function ConsultaBuscarUbicacionCodigo(Conn As SqlConnection,
                                                  Transaccion As SqlTransaction,
                                                  Datos As DatosConsultarUbicacion,
                                                  Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarUbicacionCodigo

        Return EjecutarConsultaAsync(Of ResultadoConsultarUbicacion)(Async Function()
                                                                         Dim Consulta As String = "dbo.ConsultaUbicacionCodigo"
                                                                         Dim Comando = New CommandDefinition(Consulta, New With {Datos.CodigoDeposito,
                                                                                                             Datos.CodigoProducto},
Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                         Dim Resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoConsultarUbicacion)(Comando).ConfigureAwait(False)
                                                                         'Como es una consulta para verificar si existe o no, se retorna
                                                                         Return ResultadoSql(Of ResultadoConsultarUbicacion).Exito(Resultado)

                                                                     End Function)



    End Function

    Public Function ConsultaInsertarUbicacion(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As IEnumerable(Of DatosInsertarUbicacionProducto),
                                              Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionConsultaSql.ConsultaInsertarUbicacion

        Return EjecutarConsultaAsync(Async Function()
                                         Dim Consulta As String = "dbo.ConsultaInsertarActualizarUbicacion"
                                         Dim comando = New CommandDefinition(Consulta, Datos, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                         Dim Resultado = Await Conn.ExecuteAsync(comando).ConfigureAwait(False)
                                         'verificamos que si afecto la consulta
                                         If Resultado > 0 Then
                                             Return ResultadoSql.Exito
                                         Else
                                             Return ResultadoSql.Fallo("Error al actualizar en la base de datos")
                                         End If

                                     End Function)




    End Function



End Class
