Imports System.Threading
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core

Public Interface IConsultorDeProductosServicio
    Function ServicioConsultaBuscarCodigo(Datos As DatosBusquedaProducto, Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)))
    Function ServicioInsertarActualizarUbicacion(Datos As DatosActualizarUbicacion, Cts As CancellationToken) As Task(Of ResultadoSql)
End Interface
