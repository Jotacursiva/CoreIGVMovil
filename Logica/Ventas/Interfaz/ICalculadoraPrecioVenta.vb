Imports CoreIGVMovil.VentaModels

Namespace Core

    Public Interface ICalculadoraPrecioVenta
        Function SeleccionarCostoSegunPolitica(Producto As ProductoBusquedaLocal, Politica As PoliticaPrecioDb) As Decimal
        Function ResolverPorcentajeMinimoDepartamento(CodigoDepartamento As String, Config As PaquetePoliticaPrecios) As Decimal
        Function CalcularPrecioDesdePorcentaje(CostoBase As Decimal, Porcentaje As Decimal, Politica As PoliticaPrecioDb, Decimales As Integer) As Decimal
        Function CalcularPorcentajeDesdePrecio(CostoBase As Decimal, PrecioVenta As Decimal, Politica As PoliticaPrecioDb) As Decimal
        Function EvaluarPorcentajeVenta(CostoBasePrincipal As Decimal,
                                        PorcentajeSolicitado As Decimal,
                                        CodigoDepartamento As String,
                                        Config As PaquetePoliticaPrecios,
                                        DecimalesPrincipal As Integer) As ResultadoCalculoPrecio
        Function EvaluarPrecioVenta(CostoBasePrincipal As Decimal,
                                   PrecioSolicitadoPrincipal As Decimal,
                                   CodigoDepartamento As String,
                                   Config As PaquetePoliticaPrecios,
                                   DecimalesPrincipal As Integer,
                                   Optional SimboloMoneda As String = "") As ResultadoCalculoPrecio
    End Interface

End Namespace