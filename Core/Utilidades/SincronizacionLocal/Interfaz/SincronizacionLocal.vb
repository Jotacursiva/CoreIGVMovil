Imports System.Threading
Imports CoreIGVMovil.Logica
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.SincronizacionLocalModels
Imports Microsoft.Data.SqlClient

Namespace Logica

    Public Interface ICatalogoTablasSincronizacion
        Function ObtenerTablasActivas() As IReadOnlyList(Of DefinicionTablaSincronizacion)
    End Interface

    Public Interface ISincronizacionLocalConsultaSql
        Function ObtenerColumnasTablaAsync(Conn As SqlConnection,
                                           Transaccion As SqlTransaction,
                                           NombreTabla As String,
                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ColumnaTablaDb)))

        Function ContarRegistrosOrigenAsync(ConnOrigen As SqlConnection,
                                            Definicion As DefinicionTablaSincronizacion,
                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of Long))

        Function CopiarTablaEnLoteAsync(ConnOrigen As SqlConnection,
                                        ConnLocal As SqlConnection,
                                        TransaccionLocal As SqlTransaction,
                                        Definicion As DefinicionTablaSincronizacion,
                                        ColumnasComunes As IReadOnlyList(Of String),
                                        TotalRegistrosOrigen As Long,
                                        AlReportarFilas As Action(Of Long),
                                        Cts As CancellationToken) As Task(Of ResultadoSql(Of Long))
    End Interface

    Public Interface ISincronizacionLocalServicio
        Function SincronizarBaseLocalAsync(AlReportarProgreso As Action(Of ProgresoSincronizacion),
                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResumenSincronizacionLocal))

        Function SincronizarBaseLocalAsync(Opciones As OpcionesSincronizacion,
                                           AlReportarProgreso As Action(Of ProgresoSincronizacion),
                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResumenSincronizacionLocal))
    End Interface

End Namespace