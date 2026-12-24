Imports System.Threading
Imports CoreIGVMovil.MonedasModels
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Interface IMonedaConsultaSql
        Function ConsultaObtenerConfiguracionActivaAsync(Conn As SqlConnection,
                                                         Transaccion As SqlTransaction,
                                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of PaqueteConfiguracionMonedas))

        Function ConsultaActualizarTasaAsync(Conn As SqlConnection,
                                             Transaccion As SqlTransaction,
                                             Datos As DatosActualizarTasa,
                                             Cts As CancellationToken) As Task(Of ResultadoSql)

        Function ConsultaCambiarMonedaPrincipalAsync(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     Datos As DatosCambioMonedaPrincipal,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface

End Namespace