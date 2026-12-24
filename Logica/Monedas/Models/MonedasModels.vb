Namespace MonedasModels

    Public Enum TipoOperacionCaja
        Venta = 1
        Abono = 2
        Devolucion = 3
        Vuelto = 4
    End Enum

    Public Class MonedaDb
        Public Property CodigoMoneda As String = String.Empty
        Public Property CodigoErp As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property Simbolo As String = String.Empty
        Public Property NumeroDecimales As Integer = 2
        Public Property EsPrincipal As Boolean
        Public Property FactorCambio As Decimal = 1D
        Public Property OperacionHaciaPrincipal As String = "M"
        Public Property PermiteCredito As Boolean
        Public Property OrdenVisual As Integer
        Public Property IsActivo As Boolean
        Public Property FechaActualizacion As DateTime
    End Class

    Public Class MedioPagoDb
        Public Property IdMedioPago As Integer
        Public Property ClaveMedio As String = String.Empty
        Public Property Nombre As String = String.Empty
        Public Property CodigoMoneda As String = String.Empty
        Public Property SimboloMoneda As String = String.Empty
        Public Property DescripcionMoneda As String = String.Empty
        Public Property FactorCambio As Decimal = 1D
        Public Property OperacionHaciaPrincipal As String = "M"
        Public Property NumeroDecimales As Integer = 2
        Public Property Canal As String = String.Empty
        Public Property AplicaVenta As Boolean
        Public Property AplicaAbono As Boolean
        Public Property AplicaDevolucion As Boolean
        Public Property AplicaVuelto As Boolean
        Public Property RequiereReferencia As Boolean
        Public Property OrdenVisual As Integer
        Public Property IsActivo As Boolean
    End Class
    Public Class AliasMonedaErpDb
        Public Property CodigoErp As String = String.Empty
        Public Property CodigoMoneda As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property IsActivo As Boolean = True
    End Class

    Public Class PaqueteConfiguracionMonedas
        Public Property MonedaPrincipal As MonedaDb
        Public Property MonedasActivas As List(Of MonedaDb) = New List(Of MonedaDb)
        Public Property MediosPagoActivos As List(Of MedioPagoDb) = New List(Of MedioPagoDb)
        Public Property AliasErpActivos As List(Of AliasMonedaErpDb) = New List(Of AliasMonedaErpDb)
    End Class

    Public Class DatosActualizarTasa
        Public Property CodigoMoneda As String = String.Empty
        Public Property NuevoFactorCambio As Decimal
        Public Property NuevaOperacionHaciaPrincipal As String = "M"
        Public Property CodigoUsuario As String = String.Empty
        Public Property Observacion As String = String.Empty
    End Class

    Public Class DatosTasaSecundaria
        Public Property CodigoMoneda As String = String.Empty
        Public Property NuevoFactorCambio As Decimal
        Public Property NuevaOperacionHaciaPrincipal As String = "M"
    End Class

    Public Class DatosCambioMonedaPrincipal
        Public Property NuevaMonedaPrincipal As String = String.Empty
        Public Property CodigoUsuario As String = String.Empty
        Public Property Observacion As String = String.Empty
        Public Property TasasRestantes As List(Of DatosTasaSecundaria) = New List(Of DatosTasaSecundaria)
    End Class

    Public Class ResultadoConversionPago
        Public Property CodigoMonedaOrigen As String = String.Empty
        Public Property CodigoMonedaPrincipal As String = String.Empty
        Public Property MontoOriginal As Decimal
        Public Property FactorCambioAplicado As Decimal
        Public Property OperacionAplicada As String = "M"
        Public Property MontoEnPrincipal As Decimal
    End Class
    Public Class ResultadoConversionPrecioProducto
        Public Property MonedaReconocida As Boolean
        Public Property EsMismaMonedaPrincipal As Boolean
        Public Property CodigoErpRecibido As String = String.Empty
        Public Property CodigoMonedaOrigen As String = String.Empty
        Public Property SimboloMonedaOrigen As String = String.Empty
        Public Property NumeroDecimalesOrigen As Integer = 2
        Public Property PrecioOrigen As Decimal
        Public Property FactorCambioAplicado As Decimal = 1D
        Public Property OperacionAplicada As String = "M"
        Public Property PrecioEnPrincipal As Decimal
        Public Property MensajeError As String = String.Empty
    End Class

End Namespace