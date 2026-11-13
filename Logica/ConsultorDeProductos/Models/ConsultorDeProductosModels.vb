

Imports CoreIGVMovil.Core

Namespace ConsultorDeProductosModels

    Public Class DatosBusquedaProducto
        Public Property TextoBusqueda As String
    End Class
    Public Class DetalleDeposito
        Inherits VMBASE
        Private _deposito As String
        Public Property Deposito As String
            Get
                Return _deposito
            End Get
            Set(value As String)
                SetProperty(_deposito, value, NameOf(Deposito))
            End Set
        End Property
        Private _nombreDeposito As String
        Public Property NombreDeposito As String
            Get
                Return _nombreDeposito
            End Get
            Set(value As String)
                SetProperty(_nombreDeposito, value, NameOf(NombreDeposito))
            End Set
        End Property
        Private _existencia As Decimal
        Public Property Existencia As Decimal
            Get
                Return _existencia
            End Get
            Set(value As Decimal)
                SetProperty(_existencia, value, NameOf(Existencia))
            End Set
        End Property
        Private _ubicacion As String
        Public Property Ubicacion As String
            Get
                Return _ubicacion
            End Get
            Set(value As String)
                SetProperty(_ubicacion, value, NameOf(Ubicacion))
            End Set
        End Property
    End Class
    Public Class DatosActualizarUbicacion
        Public Property CodigoDeposito As String
        Public Property CodigoProducto As String
        Public Property Ubicacion As String

    End Class

    Public Class ResultadoBusquedaProducto
        Public Property Codigo As String
        Public Property Producto As String
        Public Property Marca As String
        Public Property Modelo As String
        Public Property ExistenciaTotal As Decimal
        Public Property DetalleDepositos As String

    End Class

    Public Class ListaProducto
        Public Property Codigo As String
        Public Property Producto As String
        Public Property Marca As String
        Public Property Modelo As String
        Public Property ExistenciaTotal As Decimal
        Public Property DetalleDepositos As String
        Public ReadOnly Property TieneExistencia As Boolean
            Get
                Return ExistenciaTotal > 0
            End Get
        End Property

    End Class

End Namespace

