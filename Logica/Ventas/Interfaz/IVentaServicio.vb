Imports System.Threading
Imports CoreIGVMovil.VentaModels

Namespace Core

    Public Interface IVentaServicio
        Function ServicioBuscarProductosAsync(Filtro As String,
                                              Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ProductoBusquedaLocal)))

        Function ServicioBuscarProductoExactoAsync(Codigo As String,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql(Of ProductoBusquedaLocal))

        Function ServicioBuscarClienteAsync(Cedula As String,
                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ClienteVentaDb))

        Function ServicioGuardarVentaAsync(Datos As DatosGuardarVenta,
                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoGuardarVenta))
        Function ServicioObtenerPoliticaPreciosAsync(Cts As CancellationToken) As Task(Of ResultadoSql(Of PaquetePoliticaPrecios))
    End Interface

End Namespace