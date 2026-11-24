Imports System.Threading
Imports CoreIGVMovil.AsignarUbicacionModels
Imports CoreIGVMovil.Core
Imports Microsoft.Data.SqlClient

Public Interface IAsignarUbicacionConsultaSql
    Function ConsultaBuscarDeposito(Conn As SqlConnection,
                                                 Transaccion As SqlTransaction,
                                                 Datos As DatosBuscarDeposito, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito))
    Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                         Datos As DatosBuscarCodigo,
                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
    Function ConsultaBuscarUbicacionCodigo(Conn As SqlConnection,
                                                 Transaccion As SqlTransaction,
                                                 Datos As DatosConsultarUbicacion,
                                                 Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion))
    Function ConsultaInsertarUbicacion(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As IEnumerable(Of DatosInsertarUbicacionProducto),
                                              Cts As CancellationToken) As Task(Of ResultadoSql)

    Function ConsultaInsertarConteoInventario(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As IEnumerable(Of DatosInsertarConteoInventario),
                                              Cts As CancellationToken) As Task(Of ResultadoSql)

    Function ConsultaValidarInventarioAbierto(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              IdInventario As Integer,
                                              CodigoDeposito As String,
                                              Cts As CancellationToken) As Task(Of ResultadoSql)

End Interface
