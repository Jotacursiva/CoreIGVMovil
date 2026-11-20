Imports System.Threading
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core

Public Interface IConsultorDeProductosServicio
    Function ServicioConsultaBuscarCodigo(Datos As DatosBusquedaProducto, Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)))
    Function ServicioInsertarActualizarUbicacion(Datos As DatosActualizarUbicacion, Cts As CancellationToken) As Task(Of ResultadoSql)

    Function ServicioActualizarFotoProducto(Datos As DatosGuardarFotoProducto, Cts As CancellationToken) As Task(Of ResultadoSql)
    Function ServicioObtenerFotoProducto(CodigoProducto As String, Cts As CancellationToken) As Task(Of ResultadoSql(Of Byte()))
End Interface
