Imports System.Threading
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core
Imports Microsoft.Data.SqlClient

Public Interface IConsultorDeProductosConsultaSql
    Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As DatosBusquedaProducto,
                                              Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)))
    Function ConsultaInsertarActualizarUbicacion(Conn As SqlConnection,
                                                        Transaccion As SqlTransaction,
                                                        Datos As DatosActualizarUbicacion,
                                                        Cts As CancellationToken) As Task(Of ResultadoSql)
End Interface
