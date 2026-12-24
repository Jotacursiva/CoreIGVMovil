Namespace CorrelativoModels

    Public Class SolicitudCorrelativo
        Public Property ClaveTipo As String = String.Empty
        Public Property CodigoUsuario As String = String.Empty
        Public Property Localidad As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property ClaveAmbitoManual As String = String.Empty
    End Class

    Public Class CorrelativoGenerado
        Public Property ClaveTipo As String = String.Empty
        Public Property Ambito As String = String.Empty
        Public Property ClaveAmbito As String = String.Empty
        Public Property Prefijo As String = String.Empty
        Public Property Numero As Long
        Public Property NumeroFormateado As String = String.Empty
    End Class

    Public Class ContadorCorrelativoDb
        Public Property ClaveTipo As String = String.Empty
        Public Property NombreTipo As String = String.Empty
        Public Property Ambito As String = String.Empty
        Public Property ClaveAmbito As String = String.Empty
        Public Property Prefijo As String = String.Empty
        Public Property Separador As String = String.Empty
        Public Property IncluirClaveAmbitoEnFormato As Boolean
        Public Property LongitudNumero As Integer
        Public Property UltimoNumero As Long
        Public Property SiguienteFormateado As String = String.Empty
        Public Property IsActivo As Boolean
        Public Property FechaActualizacion As DateTime
    End Class

    Public Class DatosAjusteCorrelativo
        Public Property ClaveTipo As String = String.Empty
        Public Property ClaveAmbito As String = String.Empty
        Public Property Prefijo As String = String.Empty
        Public Property Separador As String = "-"
        Public Property IncluirClaveAmbitoEnFormato As Boolean
        Public Property LongitudNumero As Integer = 8
        Public Property NuevoUltimoNumero As Long
        Public Property IsActivo As Boolean = True
    End Class

End Namespace