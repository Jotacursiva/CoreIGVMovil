
Imports System.Threading
Imports CoreIGVMovil.AperturaCajaModels

Namespace Core

    Public Interface IAperturaCajaServicio
        Function ServicioValidarORegistrarCajaAsync(Datos As DatosAperturaCaja,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoValidacionCaja))

        Function ServicioObtenerCajaAbiertaEquipoAsync(IdDispositivo As String,
                                                       Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb))

        Function ServicioCerrarCajaActivaAsync(CodigoUsuarioCierre As String,
                                               Cts As CancellationToken) As Task(Of ResultadoSql)
    End Interface


End Namespace

