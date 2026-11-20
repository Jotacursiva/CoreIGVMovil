Namespace Core
    Public Class ConfiguracionJSONModels
        Public Class DatosConexionLocalOpciones
            Public Property Servidor As String
            Public Property BaseDatos As String
            Public Property Usuario As String
            Public Property Contraseña As String
        End Class
        Public Class DatosConexionPrincipalOpciones
            Public Property Servidor As String
            Public Property BaseDatos As String
            Public Property Usuario As String
            Public Property Contraseña As String
        End Class
        Public Class DatosConexionStellarOpciones
            Public Property Servidor As String
            Public Property BaseDatos As String
            Public Property Usuario As String
            Public Property Contraseña As String
        End Class
        Public Class DatosConexionCanasto
            Public Property Servidor As String
            Public Property BaseDatos As String
            Public Property Usuario As String
            Public Property Contraseña As String
        End Class

        Public Class DatosEmpresaOpciones
            Public Property Empresa As String
            Public Property Rif As String
            Public Property Direccion As String
            Public Property Telefono As String
            Public Property RutaImagen As String
        End Class

        Public Class ConfiguracionCajaOpciones
            Public Property Impresora As String
            Public Property Sucursal As String
            Public Property Deposito As String
            Public Property VendedorDefault As String
            Public Property CodigoLocalidad As String
            Public Property CodigoVenta As String
            Public Property ConceptoVenta As String
            Public Property NombreCaja As String
            Public Property CodigoCaja As String
        End Class



    End Class

End Namespace


