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
    Function ConsultaActualizarFotoProducto(Conn As SqlConnection,
                                                   Transaccion As SqlTransaction,
                                                   Datos As DatosGuardarFotoProducto,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql)
    Function ConsultaObtenerFotoProducto(Conn As SqlConnection,
                                                Transaccion As SqlTransaction,
                                                CodigoProducto As String,
                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of Byte()))
End Interface
