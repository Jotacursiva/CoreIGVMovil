Imports CoreIGVMovil.Core

Namespace RecepcionCanastoModels


    Public Class RecepcionCanastoModels
        Inherits VMBASE




        Public Class ListaProducto
            Inherits VMBASE
            Public Property Codigo As String
            Public Property Producto As String
            Public Property Marca As String
            Public Property Modelo As String
            Private _cantidad As Decimal
            Public Property Cantidad As Decimal
                Get
                    Return _cantidad
                End Get
                Set(value As Decimal)
                    SetProperty(_cantidad, value, NameOf(Cantidad))
                End Set
            End Property
        End Class



        Public Class DatosBuscarCodigo
            Public Property Codigo As String
        End Class
        Public Class ResultadoBuscarCodigo
            Public Property Codigo As String
            Public Property Producto As String
            Public Property Marca As String
            Public Property Modelo As String

        End Class














    End Class



End Namespace
