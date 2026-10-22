


Namespace AsignarUbicacionModels
    Public Class DatosInsertarUbicacionProducto
        Public Property CodigoDeposito As String
        Public Property CodigoProducto As String
        Public Property Ubicacion As String
    End Class

    Public Class DatosBuscarDeposito
        Public Property CodigoDeposito As String
    End Class
    Public Class ResultadoBuscarDeposito
        Public Property DescripcionDeposito As String
    End Class
    Public Class DatosBuscarCodigo
        Public Property CodigoProducto As String
    End Class
    Public Class ResultadoBuscarCodigo
        Public Property Codigo As String
        Public Property Descripcion As String
        Public Property Marca As String
        Public Property Modelo As String
    End Class

    Public Class DatosConsultarUbicacion
        Public Property CodigoDeposito As String
        Public Property CodigoProducto As String
    End Class
    Public Class ResultadoConsultarUbicacion
        Public Property Ubicacion As String
    End Class


    Public Class ListaProducto
        Public Property Codigo As String
        Public Property Producto As String
        Public Property Marca As String
        Public Property Modelo As String
    End Class

    Public Enum Enfocar
        TbDeposito
        TbUbicacion
        TbCodigo
    End Enum






End Namespace
