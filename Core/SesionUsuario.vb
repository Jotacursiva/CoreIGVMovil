



Imports CoreIGVMovil.InicioSesionModels

Namespace Core


    Public NotInheritable Class MetodoSesion
        Private Sub New()
        End Sub
        Public Const CLAVE As String = "CLAVE"
        Public Const HUELLA As String = "HUELLA"
    End Class


    Public Class SesionUsuario
        Implements ISesionUsuario

        Private _codigoUsuario As String = String.Empty
        Private _loginUsuario As String = String.Empty
        Private _nombreCompleto As String = String.Empty
        Private _localidad As String = String.Empty
        Private _isSuperUsuario As Boolean = False
        Private _isAccesoTodosDepositos As Boolean = False
        Private _isHuellaActiva As Boolean = False
        Private _versionPermisos As Integer = 1
        Private _idRol As Integer? = Nothing
        Private _claveRol As String = String.Empty
        Private _nombreRol As String = String.Empty
        Private _nivelJerarquiaRol As Integer = 0
        Private _claveOpcionInicial As String = String.Empty
        Private _rutaInicialApp As String = String.Empty
        Private _rolesUsuario As New List(Of RolUsuario)
        Private _clavesRolesActivos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _clavesActivas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _depositoActivos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _opcionesMenu As New List(Of OpcionMenu)
        Private _requiereBaseLocal As Boolean = False
        Private _requiereAperturaCaja As Boolean = False

        Public ReadOnly Property RequiereAperturaCaja As Boolean Implements ISesionUsuario.RequiereAperturaCaja
            Get
                Return _requiereAperturaCaja
            End Get
        End Property

        Public ReadOnly Property RequiereBaseLocal As Boolean Implements ISesionUsuario.RequiereBaseLocal
            Get
                Return _requiereBaseLocal
            End Get
        End Property


        Public ReadOnly Property IsAutenticado As Boolean Implements ISesionUsuario.IsAutenticado
            Get
                Return Not String.IsNullOrWhiteSpace(_codigoUsuario)
            End Get
        End Property

        Public ReadOnly Property CodigoUsuario As String Implements ISesionUsuario.CodigoUsuario
            Get
                Return _codigoUsuario
            End Get
        End Property

        Public ReadOnly Property LoginUsuario As String Implements ISesionUsuario.LoginUsuario
            Get
                Return _loginUsuario
            End Get
        End Property

        Public ReadOnly Property NombreCompleto As String Implements ISesionUsuario.NombreCompleto
            Get
                Return _nombreCompleto
            End Get
        End Property

        Public ReadOnly Property Localidad As String Implements ISesionUsuario.Localidad
            Get
                Return _localidad
            End Get
        End Property

        Public ReadOnly Property IsSuperUsuario As Boolean Implements ISesionUsuario.IsSuperUsuario
            Get
                Return _isSuperUsuario
            End Get
        End Property

        Public ReadOnly Property IsAccesoTodosDepositos As Boolean Implements ISesionUsuario.IsAccesoTodosDepositos
            Get
                Return _isAccesoTodosDepositos
            End Get
        End Property

        Public ReadOnly Property IsHuellaActiva As Boolean Implements ISesionUsuario.IsHuellaActiva
            Get
                Return _isHuellaActiva
            End Get
        End Property

        Public ReadOnly Property VersionPermisos As Integer Implements ISesionUsuario.VersionPermisos
            Get
                Return _versionPermisos
            End Get
        End Property

        Public ReadOnly Property IdRol As Integer? Implements ISesionUsuario.IdRol
            Get
                Return _idRol
            End Get
        End Property

        Public ReadOnly Property ClaveRol As String Implements ISesionUsuario.ClaveRol
            Get
                Return _claveRol
            End Get
        End Property

        Public ReadOnly Property NombreRol As String Implements ISesionUsuario.NombreRol
            Get
                Return _nombreRol
            End Get
        End Property

        Public ReadOnly Property NivelJerarquiaRol As Integer Implements ISesionUsuario.NivelJerarquiaRol
            Get
                Return _nivelJerarquiaRol
            End Get
        End Property

        Public ReadOnly Property ClaveOpcionInicial As String Implements ISesionUsuario.ClaveOpcionInicial
            Get
                Return _claveOpcionInicial
            End Get
        End Property

        Public ReadOnly Property RutaInicialApp As String Implements ISesionUsuario.RutaInicialApp
            Get
                Return _rutaInicialApp
            End Get
        End Property

        Public ReadOnly Property RolesUsuario As IReadOnlyList(Of RolUsuario) Implements ISesionUsuario.RolesUsuario
            Get
                Return _rolesUsuario.AsReadOnly()
            End Get
        End Property

        Public ReadOnly Property OpcionesMenu As IReadOnlyList(Of OpcionMenu) Implements ISesionUsuario.OpcionesMenu
            Get
                Return _opcionesMenu.AsReadOnly()
            End Get
        End Property

        Public Sub IniciarSesion(CodigoUsuario As String,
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
                                 RequiereAperturaCaja As Boolean) Implements ISesionUsuario.IniciarSesion

            _codigoUsuario = If(CodigoUsuario, String.Empty).Trim()
            _loginUsuario = If(LoginUsuario, String.Empty).Trim()
            _nombreCompleto = If(NombreCompleto, String.Empty).Trim()
            _localidad = If(Localidad, String.Empty).Trim()
            _isSuperUsuario = IsSuperUsuario
            _isAccesoTodosDepositos = IsAccesoTodosDepositos
            _isHuellaActiva = IsHuellaActiva
            _versionPermisos = VersionPermisos
            _idRol = IdRol
            _claveRol = If(ClaveRol, String.Empty).Trim()
            _nombreRol = If(NombreRol, String.Empty).Trim()
            _nivelJerarquiaRol = NivelJerarquiaRol
            _claveOpcionInicial = If(ClaveOpcionInicial, String.Empty).Trim()
            _rutaInicialApp = If(RutaInicialApp, String.Empty).Trim()
            _requiereAperturaCaja = RequiereAperturaCaja
            _requiereBaseLocal = RequiereBaseLocal

            _rolesUsuario.Clear()
            _clavesRolesActivos.Clear()
            If Not String.IsNullOrEmpty(_claveRol) Then
                _clavesRolesActivos.Add(_claveRol)
            End If

            Dim ListaRoles = If(RolesUsuario?.ToList(), New List(Of RolUsuario))
            For Each rol In ListaRoles
                If rol Is Nothing Then Continue For
                Dim ClaveLimpia = If(rol.Clave, String.Empty).Trim()
                If String.IsNullOrEmpty(ClaveLimpia) Then Continue For
                rol.Clave = ClaveLimpia
                rol.NombreRol = If(rol.NombreRol, String.Empty).Trim()
                _rolesUsuario.Add(rol)
                _clavesRolesActivos.Add(ClaveLimpia)
            Next

            Dim ListaCompleta = If(Opciones?.ToList(), New List(Of OpcionMenu))
            _clavesActivas.Clear()
            _opcionesMenu.Clear()
            For Each opcion In ListaCompleta
                If opcion Is Nothing Then Continue For
                Dim ClaveLimpia = If(opcion.Clave, String.Empty).Trim()
                If Not String.IsNullOrEmpty(ClaveLimpia) Then _clavesActivas.Add(ClaveLimpia)
                If Not String.Equals(If(opcion.Tipo, String.Empty).Trim(), "ACCION", StringComparison.OrdinalIgnoreCase) Then
                    _opcionesMenu.Add(opcion)
                End If
            Next

            _depositoActivos.Clear()
            Dim DepositoCompleto = If(Depositos?.ToList(), New List(Of String))
            For Each deposito In DepositoCompleto
                If deposito Is Nothing Then Continue For
                Dim DepositoLimpio = deposito.Trim()
                If Not String.IsNullOrEmpty(DepositoLimpio) Then _depositoActivos.Add(DepositoLimpio)
            Next
        End Sub

        Public Sub CerrarSesion() Implements ISesionUsuario.CerrarSesion
            _codigoUsuario = String.Empty
            _loginUsuario = String.Empty
            _nombreCompleto = String.Empty
            _localidad = String.Empty
            _isSuperUsuario = False
            _isAccesoTodosDepositos = False
            _isHuellaActiva = False
            _versionPermisos = 1
            _idRol = Nothing
            _claveRol = String.Empty
            _nombreRol = String.Empty
            _nivelJerarquiaRol = 0
            _claveOpcionInicial = String.Empty
            _rutaInicialApp = String.Empty
            _rolesUsuario.Clear()
            _clavesRolesActivos.Clear()
            _clavesActivas.Clear()
            _depositoActivos.Clear()
            _opcionesMenu.Clear()
        End Sub

        Public Function TieneOpcion(Clave As String) As Boolean Implements ISesionUsuario.TieneOpcion
            If Not IsAutenticado OrElse String.IsNullOrWhiteSpace(Clave) Then Return False
            Return _clavesActivas.Contains(Clave.Trim())
        End Function

        Public Function TieneAlgunaOpcion(ParamArray Claves As String()) As Boolean Implements ISesionUsuario.TieneAlgunaOpcion
            If Not IsAutenticado OrElse Claves Is Nothing OrElse Claves.Length = 0 Then Return False
            For Each clave In Claves
                If Not String.IsNullOrWhiteSpace(clave) AndAlso _clavesActivas.Contains(clave.Trim()) Then
                    Return True
                End If
            Next
            Return False
        End Function
        Public Function TieneTodasLasOpciones(ParamArray Claves As String()) As Boolean Implements ISesionUsuario.TieneTodasLasOpciones
            If Not IsAutenticado OrElse Claves Is Nothing OrElse Claves.Length = 0 Then Return False
            For Each clave In Claves
                If String.IsNullOrWhiteSpace(clave) OrElse Not _clavesActivas.Contains(clave.Trim()) Then
                    Return False
                End If
            Next
            Return True
        End Function

        Public Function TieneAccesoDeposito(CodigoDeposito As String) As Boolean Implements ISesionUsuario.TieneAccesoDeposito
            If Not IsAutenticado OrElse String.IsNullOrWhiteSpace(CodigoDeposito) Then Return False
            If _isSuperUsuario OrElse _isAccesoTodosDepositos Then Return True
            Return _depositoActivos.Contains(CodigoDeposito.Trim())
        End Function

        Public Function TieneNivelMinimo(NivelRequerido As Integer) As Boolean Implements ISesionUsuario.TieneNivelMinimo
            If Not IsAutenticado Then Return False
            If _isSuperUsuario Then Return True
            Return _nivelJerarquiaRol >= NivelRequerido
        End Function

        Public Function TieneRol(ClaveRol As String) As Boolean Implements ISesionUsuario.TieneRol
            If Not IsAutenticado OrElse String.IsNullOrWhiteSpace(ClaveRol) Then Return False
            If _isSuperUsuario Then Return True
            Return _clavesRolesActivos.Contains(ClaveRol.Trim())
        End Function

    End Class


End Namespace

