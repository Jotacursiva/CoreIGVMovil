Imports System.Threading
Imports CoreIGVMovil.CorrelativoModels

Namespace Core

    Public Interface ICorrelativoServicio
        Function ServicioPrevisualizarSiguienteAsync(Solicitud As SolicitudCorrelativo,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado))

        Function ServicioListarContadoresAsync(ClaveTipoFiltro As String,
                                               Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ContadorCorrelativoDb)))

        Function ServicioAjustarContadorAsync(Datos As DatosAjusteCorrelativo,
                                              Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface

End Namespace