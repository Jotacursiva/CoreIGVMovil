Namespace AperturaCajaModels

    Public Enum EstadoValidacionCaja
        Ninguno = 0
        PermitirCajaPropia = 1
        PermitirCajaNuevaRegistrada = 2
        BloqueadaPorOtroUsuario = 3
    End Enum

    Public Class CajaAbiertaDb
        Public Property IdApertura As Long
        Public Property NumeroCajaVendedor As Long
        Public Property CodigoCajaFormateado As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreEquipo As String = String.Empty
        Public Property CodigoUsuario As String = String.Empty
        Public Property LoginUsuario As String = String.Empty
        Public Property NombreUsuario As String = String.Empty
        Public Property Localidad As String = String.Empty
        Public Property Estado As String = String.Empty
        Public Property MontoInicial As Decimal = 0D
        Public Property Observacion As String = String.Empty
        Public Property FechaApertura As DateTime
    End Class

    Public Class DatosAperturaCaja
        Public Property NumeroCajaVendedor As Long
        Public Property CodigoCajaFormateado As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreEquipo As String = String.Empty
        Public Property CodigoUsuario As String = String.Empty
        Public Property LoginUsuario As String = String.Empty
        Public Property NombreUsuario As String = String.Empty
        Public Property Localidad As String = String.Empty
        Public Property MontoInicial As Decimal = 0D
        Public Property Observacion As String = String.Empty
    End Class

    Public Class ResultadoValidacionCaja
        Public Property Estado As EstadoValidacionCaja = EstadoValidacionCaja.Ninguno
        Public Property CajaActiva As CajaAbiertaDb
        Public Property Mensaje As String = String.Empty
    End Class

End Namespace