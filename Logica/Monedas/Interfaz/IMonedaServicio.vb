Imports System.Threading
Imports CoreIGVMovil.MonedasModels

Namespace Core

    Public Interface IMonedaServicio
        Function ServicioObtenerConfiguracionActivaAsync(Cts As CancellationToken) As Task(Of ResultadoSql(Of PaqueteConfiguracionMonedas))
        Function ServicioObtenerMediosPagoPorOperacionAsync(Operacion As TipoOperacionCaja, Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of MedioPagoDb)))
        Function ServicioActualizarTasaAsync(Datos As DatosActualizarTasa, Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ServicioCambiarMonedaPrincipalAsync(Datos As DatosCambioMonedaPrincipal, Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface

End Namespace