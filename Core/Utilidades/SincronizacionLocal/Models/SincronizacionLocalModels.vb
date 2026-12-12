Imports CoreIGVMovil.Core

Namespace SincronizacionLocalModels

    Public Class DefinicionTablaSincronizacion
        Public Property Clave As String = String.Empty
        Public Property NombreAmigable As String = String.Empty
        Public Property TipoBaseOrigen As TipoBaseDatos = TipoBaseDatos.Principal
        Public Property TipoBaseDestino As TipoBaseDatos = TipoBaseDatos.Local
        Public Property TablaOrigen As String = String.Empty
        Public Property TablaDestino As String = String.Empty
        Public Property FiltroWhere As String = String.Empty
        Public Property ColumnasIncluidas As New List(Of String)
        Public Property ColumnasExcluidas As New List(Of String)
        Public Property MantenerIdentity As Boolean = True
        Public Property UsarTruncate As Boolean = True
        Public Property TamanoLote As Integer = 2000
        Public Property TimeoutSegundos As Integer = 300
        Public Property Orden As Integer = 10
        Public Property Activa As Boolean = True
    End Class

    Public Class OpcionesSincronizacion
        Public Property TipoBaseOrigenOverride As TipoBaseDatos?
        Public Property TipoBaseDestinoOverride As TipoBaseDatos?
        Public Property BaseDatosOrigenOverride As String = String.Empty
        Public Property BaseDatosDestinoOverride As String = String.Empty
        Public Property ClavesTablasFiltradas As New List(Of String)
    End Class

    Public Class ColumnaTablaDb
        Public Property NombreColumna As String = String.Empty
        Public Property EsIdentity As Boolean
    End Class

    Public Class ProgresoSincronizacion
        Public Property IndiceTablaActual As Integer
        Public Property TotalTablas As Integer
        Public Property NombreTablaActual As String = String.Empty
        Public Property MensajePrincipal As String = String.Empty
        Public Property Detalle As String = String.Empty
        Public Property RegistrosCopiadosTabla As Long
        Public Property TotalRegistrosTabla As Long
        Public Property PorcentajeGlobal As Double
    End Class

    Public Class ResumenTablaSincronizada
        Public Property Clave As String = String.Empty
        Public Property NombreAmigable As String = String.Empty
        Public Property RegistrosCopiados As Long
        Public Property DuracionMilisegundos As Long
    End Class

    Public Class ResumenSincronizacionLocal
        Public Property TablasSincronizadas As New List(Of ResumenTablaSincronizada)
        Public Property TotalRegistrosCopiados As Long
        Public Property DuracionTotalMilisegundos As Long
    End Class

End Namespace


