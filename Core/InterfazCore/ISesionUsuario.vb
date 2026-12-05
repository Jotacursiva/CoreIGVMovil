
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
        ReadOnly Property OpcionesMenu As IReadOnlyList(Of OpcionMenu)


        Function TieneOpcion(Clave As String) As Boolean
        Function TieneAccesoDeposito(CodigoDeposito As String) As Boolean
        Sub IniciarSesion(CodigoUsuario As String,
                          LoginUsuario As String,
                          NombreCompleto As String,
                          Localidad As String,
                          IsSuperUsuario As Boolean,
                          IsAccesoTodosDepositos As Boolean,
                          IsHuellaActiva As Boolean,
                          VersionPermisos As Integer,
                          Opciones As IEnumerable(Of OpcionMenu),
                          Depositos As IEnumerable(Of String))
        Sub CerrarSesion()


    End Interface



End Namespace

