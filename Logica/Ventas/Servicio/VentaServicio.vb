Imports System.Threading
Imports CoreIGVMovil.CorrelativoModels
Imports CoreIGVMovil.VentaModels

Namespace Core

    Public Class VentaServicio
        Inherits ServicioBase
        Implements IVentaServicio

        Private ReadOnly _consultaSql As IVentaConsultaSql
        Private ReadOnly _correlativoSql As ICorrelativoConsultaSql
        Private ReadOnly _calculadoraPrecio As ICalculadoraPrecioVenta

        Public Sub New(FabricaConexion As IFabricaConexion,
                       ConsultaSql As IVentaConsultaSql,
                       CorrelativoSql As ICorrelativoConsultaSql,
                       CalculadoraPrecio As ICalculadoraPrecioVenta)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
            _correlativoSql = CorrelativoSql
            _calculadoraPrecio = CalculadoraPrecio
        End Sub

        Public Async Function ServicioBuscarProductosAsync(Filtro As String,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ProductoBusquedaLocal))) Implements IVentaServicio.ServicioBuscarProductosAsync
            If String.IsNullOrWhiteSpace(Filtro) Then
                Return ResultadoSql(Of List(Of ProductoBusquedaLocal)).Exito(New List(Of ProductoBusquedaLocal)())
            End If

            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Local,
                Async Function(ConexionLocal)
                    Return Await _consultaSql.ConsultaBuscarProductosLocalAsync(ConexionLocal, Filtro.Trim(), 25, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioBuscarProductoExactoAsync(Codigo As String,
                                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of ProductoBusquedaLocal)) Implements IVentaServicio.ServicioBuscarProductoExactoAsync
            If String.IsNullOrWhiteSpace(Codigo) Then
                Return ResultadoSql(Of ProductoBusquedaLocal).Exito(Nothing)
            End If

            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Local,
                Async Function(ConexionLocal)
                    Return Await _consultaSql.ConsultaBuscarProductoExactoLocalAsync(ConexionLocal, Codigo.Trim(), Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioBuscarClienteAsync(Cedula As String,
                                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of ClienteVentaDb)) Implements IVentaServicio.ServicioBuscarClienteAsync
            If String.IsNullOrWhiteSpace(Cedula) Then
                Return ResultadoSql(Of ClienteVentaDb).Exito(Nothing)
            End If

            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(ConexionPrincipal)
                    Return Await _consultaSql.ConsultaBuscarClientePorCedulaAsync(ConexionPrincipal, Cedula.Trim(), Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioGuardarVentaAsync(Datos As DatosGuardarVenta,
                                                        Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoGuardarVenta)) Implements IVentaServicio.ServicioGuardarVentaAsync
            If Datos Is Nothing Then
                Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("Los datos de la venta son obligatorios.")
            End If

            If Datos.IdAperturaCaja <= 0 Then
                Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("No existe una apertura de caja activa para registrar la venta.")
            End If

            If String.IsNullOrWhiteSpace(Datos.CodigoVendedor) Then
                Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("El vendedor no se encuentra autenticado.")
            End If

            If Datos.Detalles Is Nothing OrElse Datos.Detalles.Count = 0 Then
                Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("Debe agregar al menos un producto antes de guardar la venta.")
            End If

            If String.IsNullOrWhiteSpace(Datos.NombreCliente) Then
                Datos.NombreCliente = "CLIENTE CONTADO"
            End If


            Return Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Dim solicitudCorrelativo As New SolicitudCorrelativo With {
                        .ClaveTipo = TiposCorrelativo.PreVenta,
                        .CodigoUsuario = Datos.CodigoVendedor.Trim(),
                        .Localidad = If(Datos.Localidad, String.Empty).Trim(),
                        .IdDispositivo = If(Datos.IdDispositivo, String.Empty).Trim()
                    }
                    Dim requiereValidarPolitica As Boolean = Datos.Detalles.Any(Function(d) d.PrecioEditadoManualmente)
                    If requiereValidarPolitica Then
                        Dim resPolitica = Await _consultaSql.ConsultaObtenerPoliticaPreciosAsync(Conexion, Transaccion, Cts).ConfigureAwait(False)
                        If resPolitica Is Nothing OrElse Not resPolitica.Exitoso OrElse resPolitica.Datos Is Nothing Then
                            Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("No se pudo validar la política vigente de precios.")
                        End If

                        For Each det In Datos.Detalles
                            If Not det.PrecioEditadoManualmente Then Continue For

                            Dim evaluacion = _calculadoraPrecio.EvaluarPrecioVenta(
            det.CostoUnitarioPrincipal,
            det.PrecioUnitarioPrincipal,
            det.CodigoDepartamento,
            resPolitica.Datos,
            2,
            Datos.CodigoMonedaPrincipal)

                            If Not evaluacion.EsValido Then
                                Return ResultadoSql(Of ResultadoGuardarVenta).Fallo($"Línea {det.NumeroLinea} ({det.CodigoProducto}): {evaluacion.MensajeError}")
                            End If

                            det.PorcentajeMinimoDepartamento = evaluacion.PorcentajeMinimoPermitido
                            det.PorcentajeGananciaAplicado = evaluacion.PorcentajeAplicado
                            det.FormulaPoliticaAplicada = evaluacion.FormulaAplicada
                        Next
                    End If
                    Dim resCorrelativo = Await _correlativoSql.ConsultaObtenerSiguienteCorrelativoAsync(
                        Conexion,
                        Transaccion,
                        solicitudCorrelativo,
                        Cts).ConfigureAwait(False)

                    If resCorrelativo Is Nothing OrElse Not resCorrelativo.Exitoso OrElse resCorrelativo.Datos Is Nothing Then
                        Return ResultadoSql(Of ResultadoGuardarVenta).Fallo(
                            If(String.IsNullOrWhiteSpace(resCorrelativo?.MensajeError),
                               "No se pudo generar el correlativo de la venta.",
                               resCorrelativo.MensajeError))
                    End If

                    Return Await _consultaSql.ConsultaInsertarVentaCompletaAsync(
                        Conexion,
                        Transaccion,
                        resCorrelativo.Datos.Numero,
                        resCorrelativo.Datos.NumeroFormateado,
                        Datos,
                        Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function
        Public Async Function ServicioObtenerPoliticaPreciosAsync(Cts As CancellationToken) As Task(Of ResultadoSql(Of PaquetePoliticaPrecios)) Implements IVentaServicio.ServicioObtenerPoliticaPreciosAsync
            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(ConexionPrincipal)
                    Return Await _consultaSql.ConsultaObtenerPoliticaPreciosAsync(ConexionPrincipal, Nothing, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function
    End Class

End Namespace