
Imports System.Threading
Imports CoreIGVMovil.Core
Imports Dapper
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports System.Data

Public Class ConsultorDeProductosConsultaSql
    Inherits ConsultaSqlBase
    Implements IConsultorDeProductosConsultaSql

    ''' <summary>
    ''' Busca el producto en la base de datos y entrega todo lo que se necesita para que se pueda trabajar.
    ''' </summary>
    ''' <param name="Conn"></param>
    ''' <param name="Transaccion"></param>
    ''' <param name="Datos"></param>
    ''' <param name="Cts"></param>
    ''' <returns></returns>
    Public Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As DatosBusquedaProducto,
                                              Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto))) Implements IConsultorDeProductosConsultaSql.ConsultaBuscarCodigo



        Return EjecutarConsultaAsync(Of IEnumerable(Of ResultadoBusquedaProducto))(Async Function()
                                                                                       Dim Consulta As String = "dbo.ConsultaBuscarCodigoGlobal"
                                                                                       Dim Comando = New CommandDefinition(Consulta, New With {Datos.TextoBusqueda}, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                                       Dim resultado = Await Conn.QueryAsync(Of ResultadoBusquedaProducto)(Comando).ConfigureAwait(False)

                                                                                       'Si no existe relacion, se notifica
                                                                                       If Not resultado.Any Then
                                                                                           Return ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)).Fallo("Codigo no encontrado en el sistema.")
                                                                                       End If

                                                                                       Return ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)).Exito(resultado)

                                                                                   End Function)

    End Function

    Public Function ConsultaInsertarActualizarUbicacion(Conn As SqlConnection,
                                                        Transaccion As SqlTransaction,
                                                        Datos As DatosActualizarUbicacion,
                                                        Cts As CancellationToken) As Task(Of ResultadoSql) Implements IConsultorDeProductosConsultaSql.ConsultaInsertarActualizarUbicacion
        Return EjecutarConsultaAsync(Async Function()
                                         Dim Consulta As String = "dbo.ConsultaInsertarActualizarUbicacion"
                                         Dim Comando = New CommandDefinition(Consulta, Datos, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                         Dim resultado = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)
                                         'si no existe actualizacion, entonces se notifica
                                         If resultado <= 0 Then
                                             Return ResultadoSql.Fallo("No se actualizo los valores en la base de datos")
                                         Else
                                             Return ResultadoSql.Exito
                                         End If
                                     End Function)
    End Function






End Class



