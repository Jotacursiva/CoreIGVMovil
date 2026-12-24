Imports System.Threading
Imports CoreIGVMovil.CorrelativoModels
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Interface ICorrelativoConsultaSql
        Function ConsultaObtenerSiguienteCorrelativoAsync(Conn As SqlConnection,
                                                          Transaccion As SqlTransaction,
                                                          Solicitud As SolicitudCorrelativo,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado))

        Function ConsultaPrevisualizarSiguienteAsync(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     Solicitud As SolicitudCorrelativo,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado))

        Function ConsultaListarContadoresAsync(Conn As SqlConnection,
                                               Transaccion As SqlTransaction,
                                               ClaveTipoFiltro As String,
                                               Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ContadorCorrelativoDb)))

        Function ConsultaAjustarContadorAsync(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As DatosAjusteCorrelativo,
                                              Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface

End Namespace