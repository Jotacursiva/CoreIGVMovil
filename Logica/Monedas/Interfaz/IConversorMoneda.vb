Imports CoreIGVMovil.MonedasModels

Namespace Core

    Public Interface IConversorMoneda
        Function ConvertirAPrincipal(Monto As Decimal, MonedaOrigen As MonedaDb, MonedaPrincipal As MonedaDb) As Decimal
        Function ConvertirDesdePrincipal(MontoPrincipal As Decimal, MonedaDestino As MonedaDb) As Decimal
        Function ConvertirEntreMonedas(Monto As Decimal, MonedaOrigen As MonedaDb, MonedaDestino As MonedaDb, MonedaPrincipal As MonedaDb) As Decimal
        Function CalcularSnapshotPago(MontoOriginal As Decimal, MonedaPago As MonedaDb, MonedaPrincipal As MonedaDb) As ResultadoConversionPago
        Function ResolverMonedaPorCodigoErp(CodigoErp As String, Configuracion As PaqueteConfiguracionMonedas) As MonedaDb
        Function ConvertirPrecioProductoAPrincipal(PrecioOrigen As Decimal, CodigoMonedaErp As String, Configuracion As PaqueteConfiguracionMonedas) As ResultadoConversionPrecioProducto
    End Interface

End Namespace