



Namespace Core

    Public Enum MetodoSesion
        CLAVE
        HUELLA

    End Enum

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
        Private _clavesActivas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _depositoActivos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _opcionesMenu As New List(Of OpcionMenu)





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

        Public ReadOnly Property OpcionesMenu As IReadOnlyList(Of OpcionMenu) Implements ISesionUsuario.OpcionesMenu
            Get
                Return _opcionesMenu.AsReadOnly()
            End Get
        End Property

        Public Sub IniciarSesion(CodigoUsuario As String, LoginUsuario As String, NombreCompleto As String, Localidad As String, IsSuperUsuario As Boolean, IsAccesoTodosDepositos As Boolean, IsHuellaActiva As Boolean, VersionPermisos As Integer, Opciones As IEnumerable(Of OpcionMenu), Depositos As IEnumerable(Of String)) Implements ISesionUsuario.IniciarSesion
            _codigoUsuario = If(CodigoUsuario, String.Empty).Trim()
            _loginUsuario = If(LoginUsuario, String.Empty).Trim()
            _nombreCompleto = If(NombreCompleto, String.Empty).Trim()
            _localidad = If(Localidad, String.Empty).Trim()
            _isSuperUsuario = IsSuperUsuario
            _isAccesoTodosDepositos = IsAccesoTodosDepositos
            _isHuellaActiva = IsHuellaActiva
            _versionPermisos = VersionPermisos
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
                Dim DepositoLimpio = If(deposito, String.Empty).Trim()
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
            _clavesActivas.Clear()
            _depositoActivos.Clear()
            _opcionesMenu.Clear()

        End Sub

        Public Function TieneOpcion(Clave As String) As Boolean Implements ISesionUsuario.TieneOpcion
            If Not IsAutenticado OrElse String.IsNullOrWhiteSpace(Clave) Then Return False
            If _isSuperUsuario Then Return True
            Return _clavesActivas.Contains(Clave.Trim)
        End Function

        Public Function TieneAccesoDeposito(CodigoDeposito As String) As Boolean Implements ISesionUsuario.TieneAccesoDeposito
            If Not IsAutenticado OrElse String.IsNullOrWhiteSpace(CodigoDeposito) Then Return False
            If _isSuperUsuario OrElse _isAccesoTodosDepositos Then Return True
            Return _depositoActivos.Contains(CodigoDeposito.Trim)
        End Function
    End Class




End Namespace

