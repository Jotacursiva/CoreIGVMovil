
Imports CoreIGVMovil.InicioSesionModels

Namespace Core

    Public Class OpcionMenu
        Public Property IdOpcion As Integer
        Public Property IdPadre As Integer?
        Public Property Clave As String = String.Empty
        Public Property Tipo As String = String.Empty
        Public Property Nombre As String = String.Empty
        Public Property RutaApp As String = String.Empty
        Public Property Icono As String = String.Empty
        Public Property Orden As Integer
        Public Property PlataformaPermitida As String = OpcionesApk.PlataformaTodas
    End Class


    Public Interface ISesionUsuario
        ReadOnly Property IsAutenticado As Boolean
        ReadOnly Property CodigoUsuario As String
        ReadOnly Property LoginUsuario As String
        ReadOnly Property NombreCompleto As String
        ReadOnly Property Localidad As String
        ReadOnly Property IsSuperUsuario As Boolean
        ReadOnly Property IsAccesoTodosDepositos As Boolean
        ReadOnly Property IsHuellaActiva As Boolean
        ReadOnly Property VersionPermisos As Integer
        ReadOnly Property IdRol As Integer?
        ReadOnly Property ClaveRol As String
        ReadOnly Property NombreRol As String
        ReadOnly Property NivelJerarquiaRol As Integer
        ReadOnly Property ClaveOpcionInicial As String
        ReadOnly Property RutaInicialApp As String
        ReadOnly Property RolesUsuario As IReadOnlyList(Of RolUsuario)
        ReadOnly Property OpcionesMenu As IReadOnlyList(Of OpcionMenu)
        ReadOnly Property RequiereBaseLocal As Boolean

        ReadOnly Property RequiereAperturaCaja As Boolean

        Function TieneOpcion(Clave As String) As Boolean
        Function TieneAlgunaOpcion(ParamArray Claves As String()) As Boolean
        Function TieneTodasLasOpciones(ParamArray Claves As String()) As Boolean
        Function TieneAccesoDeposito(CodigoDeposito As String) As Boolean
        Function TieneNivelMinimo(NivelRequerido As Integer) As Boolean
        Function TieneRol(ClaveRol As String) As Boolean

        Sub IniciarSesion(CodigoUsuario As String,
                          LoginUsuario As String,
                          NombreCompleto As String,
                          Localidad As String,
                          IsSuperUsuario As Boolean,
                          IsAccesoTodosDepositos As Boolean,
                          IsHuellaActiva As Boolean,
                          VersionPermisos As Integer,
                          IdRol As Integer?,
                          ClaveRol As String,
                          NombreRol As String,
                          NivelJerarquiaRol As Integer,
                          ClaveOpcionInicial As String,
                          RutaInicialApp As String,
                          RolesUsuario As IEnumerable(Of RolUsuario),
                          Opciones As IEnumerable(Of OpcionMenu),
                          Depositos As IEnumerable(Of String),
                          RequiereBaseLocal As Boolean,
                          RequiereAperturaCaja As Boolean)


        Sub CerrarSesion()
    End Interface


End Namespace

