Imports System.Threading
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core

Public Interface IConsultorDeProductosServicio
    Function ServicioConsultaBuscarCodigo(Datos As DatosBusquedaProducto, Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)))
End Interface
