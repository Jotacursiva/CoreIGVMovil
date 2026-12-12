

Imports System.Threading
Imports CoreIGVMovil.AperturaCajaModels
Imports Microsoft.Data.SqlClient

Namespace Core


    Public Interface IAperturaCajaConsultaSql
        Function ConsultaObtenerCajaAbiertaPorEquipoAsync(Conn As SqlConnection,
                                                          Transaccion As SqlTransaction,
                                                          IdDispositivo As String,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb))

        Function ConsultaRegistrarAperturaCajaAsync(Conn As SqlConnection,
                                                    Transaccion As SqlTransaction,
                                                    Datos As DatosAperturaCaja,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb))

        Function ConsultaCerrarCajaAsync(Conn As SqlConnection,
                                         Transaccion As SqlTransaction,
                                         IdApertura As Long,
                                         CodigoUsuarioCierre As String,
                                         Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface



End Namespace




