Imports System.Threading
Imports CoreIGVMovil.VentaModels
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Interface IVentaConsultaSql
        Function ConsultaBuscarProductosLocalAsync(ConnLocal As SqlConnection,
                                                   Filtro As String,
                                                   Limite As Integer,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ProductoBusquedaLocal)))

        Function ConsultaBuscarProductoExactoLocalAsync(ConnLocal As SqlConnection,
                                                        Codigo As String,
                                                        Cts As CancellationToken) As Task(Of ResultadoSql(Of ProductoBusquedaLocal))

        Function ConsultaBuscarClientePorCedulaAsync(ConnPrincipal As SqlConnection,
                                                     Cedula As String,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql(Of ClienteVentaDb))

        Function ConsultaInsertarVentaCompletaAsync(ConnPrincipal As SqlConnection,
                                                    Transaccion As SqlTransaction,
                                                    CorrelativoNumero As Long,
                                                    NumeroVenta As String,
                                                    Datos As DatosGuardarVenta,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoGuardarVenta))
        Function ConsultaObtenerPoliticaPreciosAsync(ConnPrincipal As SqlConnection,
                                             Transaccion As SqlTransaction,
                                             Cts As CancellationToken) As Task(Of ResultadoSql(Of PaquetePoliticaPrecios))
    End Interface

End Namespace