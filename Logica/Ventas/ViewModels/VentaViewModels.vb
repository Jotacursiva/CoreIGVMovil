Imports System.Collections.ObjectModel
Imports System.Globalization
Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.CorrelativoModels
Imports CoreIGVMovil.Mensajeria
Imports CoreIGVMovil.MonedasModels
Imports CoreIGVMovil.VentaModels
Imports Microsoft.Maui.ApplicationModel
Imports Microsoft.Maui.Controls

Namespace Logica

    Public Class VentaViewModels
        Inherits VMBASE

#Region "Dependencias y Estado Interno"

        Private ReadOnly _ventaServicio As IVentaServicio
        Private ReadOnly _monedaServicio As IMonedaServicio
        Private ReadOnly _conversor As IConversorMoneda
        Private ReadOnly _calculadoraPrecio As ICalculadoraPrecioVenta
        Private ReadOnly _correlativoServicio As ICorrelativoServicio
        Private ReadOnly _sesionUsuario As ISesionUsuario
        Private ReadOnly _sesionCaja As ISesionCaja
        Private ReadOnly _storage As IAlmacenamientoSeguro
        Private ReadOnly _dialogService As IdialogService
        Private ReadOnly _messenger As IMessenger

        Private _configMonedas As PaqueteConfiguracionMonedas = Nothing
        Private _monedaVisualActiva As MonedaDb = Nothing
        Private _politicaPrecios As PaquetePoliticaPrecios = New PaquetePoliticaPrecios()
        Private _ctsBusqueda As CancellationTokenSource = Nothing
        Private _inicializado As Boolean = False

        Public Event SolicitarFocoBuscador As EventHandler
        Public Event SolicitarFocoCantidad As EventHandler
        Public Event SolicitarFocoPrecioEntrada As EventHandler

#End Region

#Region "Propiedades de Cabecera, Permisos y Moneda Visual"

        Public ReadOnly Property PuedeCobrar As Boolean
            Get
                Return _sesionUsuario.TieneOpcion(OpcionesApk.AccionVentaCobrar)
            End Get
        End Property

        Public ReadOnly Property PuedeEditarPrecio As Boolean
            Get
                Return _sesionUsuario.TieneOpcion(OpcionesApk.AccionVentaEditarPrecio)
            End Get
        End Property

        Public ReadOnly Property EsPrecioSoloLectura As Boolean
            Get
                Return Not PuedeEditarPrecio
            End Get
        End Property

        Public ReadOnly Property NombreVendedorActivo As String
            Get
                Return _sesionUsuario.NombreCompleto
            End Get
        End Property

        Public ReadOnly Property CodigoCajaActiva As String
            Get
                If _sesionCaja.TieneCajaActiva AndAlso _sesionCaja.CajaActiva IsNot Nothing Then
                    If Not String.IsNullOrWhiteSpace(_sesionCaja.CajaActiva.CodigoCajaFormateado) Then
                        Return _sesionCaja.CajaActiva.CodigoCajaFormateado
                    End If
                    Return $"Caja #{_sesionCaja.CajaActiva.IdApertura}"
                End If
                Return "Sin caja activa"
            End Get
        End Property

        Public ReadOnly Property FechaActualTexto As String
            Get
                Return DateTime.Now.ToString("dd/MM/yyyy")
            End Get
        End Property

        Private _numeroVentaEstimado As String = "PENDIENTE"
        Public Property NumeroVentaEstimado As String
            Get
                Return _numeroVentaEstimado
            End Get
            Set(value As String)
                SetProperty(_numeroVentaEstimado, value, NameOf(NumeroVentaEstimado))
            End Set
        End Property

        Private _textoEstadoCarga As String = "Cargando punto de venta..."
        Public Property TextoEstadoCarga As String
            Get
                Return _textoEstadoCarga
            End Get
            Set(value As String)
                SetProperty(_textoEstadoCarga, value, NameOf(TextoEstadoCarga))
            End Set
        End Property

        Public ReadOnly Property SimboloMonedaPrincipal As String
            Get
                Return If(_configMonedas?.MonedaPrincipal?.Simbolo, "")
            End Get
        End Property

        Public ReadOnly Property SimboloMonedaVisual As String
            Get
                Dim moneda = ObtenerMonedaVisualSegura()
                Return If(moneda?.Simbolo, SimboloMonedaPrincipal)
            End Get
        End Property

        Public ReadOnly Property DecimalesMonedaVisual As Integer
            Get
                Dim moneda = ObtenerMonedaVisualSegura()
                Return If(moneda IsNot Nothing, Math.Max(0, Math.Min(6, moneda.NumeroDecimales)), 2)
            End Get
        End Property

        Public ReadOnly Property EtiquetaPrecioEntrada As String
            Get
                Dim simbolo As String = SimboloMonedaVisual
                If String.IsNullOrWhiteSpace(simbolo) Then Return "PRECIO UNIT."
                Return $"PRECIO ({simbolo})"
            End Get
        End Property

        Public ReadOnly Property EtiquetaColumnaPrecio As String
            Get
                Dim simbolo As String = SimboloMonedaVisual
                If String.IsNullOrWhiteSpace(simbolo) Then Return "P. UNITARIO"
                Return $"P. UNITARIO ({simbolo})"
            End Get
        End Property

        Public ReadOnly Property EtiquetaColumnaTotal As String
            Get
                Dim simbolo As String = SimboloMonedaVisual
                If String.IsNullOrWhiteSpace(simbolo) Then Return "TOTAL"
                Return $"TOTAL ({simbolo})"
            End Get
        End Property

        Public ReadOnly Property EtiquetaTotalPagar As String
            Get
                Dim moneda = ObtenerMonedaVisualSegura()
                If moneda Is Nothing OrElse String.IsNullOrWhiteSpace(moneda.Descripcion) Then
                    Return "TOTAL A PAGAR"
                End If
                Return $"TOTAL A PAGAR ({moneda.Descripcion.Trim().ToUpperInvariant()})"
            End Get
        End Property

        Public ReadOnly Property MostrarTasaMonedaVisual As Boolean
            Get
                Dim moneda = ObtenerMonedaVisualSegura()
                Return moneda IsNot Nothing AndAlso Not moneda.EsPrincipal
            End Get
        End Property

        Public ReadOnly Property TextoTasaMonedaVisual As String
            Get
                Dim moneda = ObtenerMonedaVisualSegura()
                If moneda Is Nothing OrElse moneda.EsPrincipal Then Return String.Empty
                Return $"Vista en {moneda.Descripcion} · Tasa {moneda.FactorCambio.ToString("N4", CultureInfo.InvariantCulture)}"
            End Get
        End Property

#End Region

#Region "Propiedades de Cliente y Condición"

        Private _cedulaCliente As String = String.Empty
        Public Property CedulaCliente As String
            Get
                Return _cedulaCliente
            End Get
            Set(value As String)
                SetProperty(_cedulaCliente, value, NameOf(CedulaCliente))
            End Set
        End Property

        Private _nombreCliente As String = "CLIENTE CONTADO"
        Public Property NombreCliente As String
            Get
                Return _nombreCliente
            End Get
            Set(value As String)
                SetProperty(_nombreCliente, value, NameOf(NombreCliente))
            End Set
        End Property

        Private _telefonoCliente As String = String.Empty
        Public Property TelefonoCliente As String
            Get
                Return _telefonoCliente
            End Get
            Set(value As String)
                SetProperty(_telefonoCliente, value, NameOf(TelefonoCliente))
            End Set
        End Property

        Private _esCredito As Boolean = False
        Public Property EsCredito As Boolean
            Get
                Return _esCredito
            End Get
            Set(value As Boolean)
                SetProperty(_esCredito, value, NameOf(EsCredito))
                OnPropertyChanged(NameOf(EtiquetaCondicion))
            End Set
        End Property

        Public ReadOnly Property EtiquetaCondicion As String
            Get
                Return If(EsCredito, "CRÉDITO", "CONTADO")
            End Get
        End Property

        Private _observacion As String = String.Empty
        Public Property Observacion As String
            Get
                Return _observacion
            End Get
            Set(value As String)
                SetProperty(_observacion, value, NameOf(Observacion))
            End Set
        End Property

#End Region

#Region "Propiedades de Captura Rápida de Productos"

        Private _textoBusquedaProducto As String = String.Empty
        Public Property TextoBusquedaProducto As String
            Get
                Return _textoBusquedaProducto
            End Get
            Set(value As String)
                SetProperty(_textoBusquedaProducto, value, NameOf(TextoBusquedaProducto))
                IniciarBusquedaConRetardo(value)
            End Set
        End Property

        Private _cantidadEntradaTexto As String = "1"
        Public Property CantidadEntradaTexto As String
            Get
                Return _cantidadEntradaTexto
            End Get
            Set(value As String)
                SetProperty(_cantidadEntradaTexto, value, NameOf(CantidadEntradaTexto))
            End Set
        End Property

        Private _precioEntradaTexto As String = String.Empty
        Public Property PrecioEntradaTexto As String
            Get
                Return _precioEntradaTexto
            End Get
            Set(value As String)
                SetProperty(_precioEntradaTexto, value, NameOf(PrecioEntradaTexto))
            End Set
        End Property

        Private _modoEscaneoRapido As Boolean = False
        Public Property ModoEscaneoRapido As Boolean
            Get
                Return _modoEscaneoRapido
            End Get
            Set(value As Boolean)
                SetProperty(_modoEscaneoRapido, value, NameOf(ModoEscaneoRapido))
            End Set
        End Property

        Private _productoPreseleccionado As ProductoBusquedaLocal = Nothing
        Public Property ProductoPreseleccionado As ProductoBusquedaLocal
            Get
                Return _productoPreseleccionado
            End Get
            Set(value As ProductoBusquedaLocal)
                SetProperty(_productoPreseleccionado, value, NameOf(ProductoPreseleccionado))
                OnPropertyChanged(NameOf(TieneProductoPreseleccionado))
                OnPropertyChanged(NameOf(ResumenPreseleccionado))
            End Set
        End Property

        Public ReadOnly Property TieneProductoPreseleccionado As Boolean
            Get
                Return ProductoPreseleccionado IsNot Nothing
            End Get
        End Property

        Public ReadOnly Property ResumenPreseleccionado As String
            Get
                If ProductoPreseleccionado Is Nothing Then Return String.Empty
                Dim bloqueAlterno As String = If(ProductoPreseleccionado.TieneCodigoAlterno,
                                                 $" ({ProductoPreseleccionado.CodigoAlternoTexto})",
                                                 String.Empty)
                Return $"{ProductoPreseleccionado.Codigo}{bloqueAlterno} - {ProductoPreseleccionado.Descripcion} | Lista: {ProductoPreseleccionado.PrecioFormateado} | {ProductoPreseleccionado.ExistenciaTexto}"
            End Get
        End Property

        Private _mostrarSugerencias As Boolean = False
        Public Property MostrarSugerencias As Boolean
            Get
                Return _mostrarSugerencias
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarSugerencias, value, NameOf(MostrarSugerencias))
            End Set
        End Property

        Private _mensajeAviso As String = String.Empty
        Public Property MensajeAviso As String
            Get
                Return _mensajeAviso
            End Get
            Set(value As String)
                SetProperty(_mensajeAviso, value, NameOf(MensajeAviso))
                OnPropertyChanged(NameOf(TieneMensajeAviso))
            End Set
        End Property

        Public ReadOnly Property TieneMensajeAviso As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(MensajeAviso)
            End Get
        End Property

#End Region

#Region "Colecciones y Totales Dinámicos"

        Public ReadOnly Property MonedasSelector As New ObservableCollection(Of OpcionMonedaVisual)()
        Public ReadOnly Property SugerenciasProductos As New ObservableCollection(Of ProductoBusquedaLocal)()
        Public ReadOnly Property DetallesCarrito As New ObservableCollection(Of ItemCarritoVenta)()
        Public ReadOnly Property TotalesPorMoneda As New ObservableCollection(Of ResumenMonedaVenta)()

        Private _subtotalPrincipal As Decimal
        Public Property SubtotalPrincipal As Decimal
            Get
                Return _subtotalPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_subtotalPrincipal, value, NameOf(SubtotalPrincipal))
            End Set
        End Property

        Private _impuestoPrincipal As Decimal
        Public Property ImpuestoPrincipal As Decimal
            Get
                Return _impuestoPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_impuestoPrincipal, value, NameOf(ImpuestoPrincipal))
            End Set
        End Property

        Private _totalPrincipal As Decimal
        Public Property TotalPrincipal As Decimal
            Get
                Return _totalPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_totalPrincipal, value, NameOf(TotalPrincipal))
                ComandoGuardarVenta?.NotificarCambios()
                ComandoGuardarYCobrar?.NotificarCambios()
            End Set
        End Property

        Private _subtotalVisual As Decimal
        Private _impuestoVisual As Decimal
        Private _totalVisual As Decimal

        Public ReadOnly Property SubtotalVisualFormateado As String
            Get
                Dim fmt As String = $"N{DecimalesMonedaVisual}"
                Return $"{SimboloMonedaVisual} {_subtotalVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property ImpuestoVisualFormateado As String
            Get
                Dim fmt As String = $"N{DecimalesMonedaVisual}"
                Return $"{SimboloMonedaVisual} {_impuestoVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property TotalVisualFormateado As String
            Get
                Dim fmt As String = $"N{DecimalesMonedaVisual}"
                Return $"{SimboloMonedaVisual} {_totalVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property TotalArticulosTexto As String
            Get
                Dim unidades As Decimal = DetallesCarrito.Sum(Function(x) x.Cantidad)
                Return $"{DetallesCarrito.Count} renglones | {unidades.ToString("N2", CultureInfo.InvariantCulture)} uds."
            End Get
        End Property

        Public ReadOnly Property TieneItems As Boolean
            Get
                Return DetallesCarrito.Count > 0
            End Get
        End Property

#End Region

#Region "Comandos"

        Public ReadOnly Property ComandoBuscarCliente As RelayCommand
        Public ReadOnly Property ComandoAgregarPreseleccionado As RelayCommand
        Public ReadOnly Property ComandoLimpiarVenta As RelayCommand
        Public ReadOnly Property ComandoGuardarVenta As RelayCommand
        Public ReadOnly Property ComandoGuardarYCobrar As RelayCommand
        Public ReadOnly Property ComandoRecargarTasas As RelayCommand
        Public ReadOnly Property ComandoCambiarMonedaVisual As Command(Of OpcionMonedaVisual)
        Public ReadOnly Property ComandoSeleccionarMonedaEquivalente As Command(Of ResumenMonedaVenta)
        Public ReadOnly Property ComandoSeleccionarSugerencia As Command(Of ProductoBusquedaLocal)
        Public ReadOnly Property ComandoSumarCantidad As Command(Of ItemCarritoVenta)
        Public ReadOnly Property ComandoRestarCantidad As Command(Of ItemCarritoVenta)
        Public ReadOnly Property ComandoEliminarItem As Command(Of ItemCarritoVenta)
        Public ReadOnly Property ComandoRestaurarPrecioListaItem As Command(Of ItemCarritoVenta)

#End Region

#Region "Constructor"

        Public Sub New(VentaServicio As IVentaServicio,
                       MonedaServicio As IMonedaServicio,
                       Conversor As IConversorMoneda,
                       CalculadoraPrecio As ICalculadoraPrecioVenta,
                       CorrelativoServicio As ICorrelativoServicio,
                       SesionUsuario As ISesionUsuario,
                       SesionCaja As ISesionCaja,
                       Storage As IAlmacenamientoSeguro,
                       DialogService As IdialogService,
                       Messenger As IMessenger)

            If CalculadoraPrecio Is Nothing Then
                Throw New ArgumentNullException(NameOf(CalculadoraPrecio))
            End If

            _ventaServicio = VentaServicio
            _monedaServicio = MonedaServicio
            _conversor = Conversor
            _calculadoraPrecio = CalculadoraPrecio
            _correlativoServicio = CorrelativoServicio
            _sesionUsuario = SesionUsuario
            _sesionCaja = SesionCaja
            _storage = Storage
            _dialogService = DialogService
            _messenger = Messenger

            ComandoBuscarCliente = New RelayCommand(AddressOf EjecutarBuscarCliente, Function() Not Busy)
            ComandoAgregarPreseleccionado = New RelayCommand(AddressOf EjecutarAgregarDesdeBarra, Function() Not Busy)
            ComandoLimpiarVenta = New RelayCommand(AddressOf EjecutarLimpiarVenta, Function() Not Busy)
            ComandoRecargarTasas = New RelayCommand(AddressOf EjecutarRecargarConfiguracion, Function() Not Busy)

            ComandoGuardarVenta = New RelayCommand(
                AddressOf EjecutarGuardarSoloVenta,
                Function() Not Busy AndAlso DetallesCarrito.Count > 0)

            ComandoGuardarYCobrar = New RelayCommand(
                AddressOf EjecutarGuardarYCobrar,
                Function() Not Busy AndAlso PuedeCobrar AndAlso DetallesCarrito.Count > 0)

            ComandoCambiarMonedaVisual = New Command(Of OpcionMonedaVisual)(AddressOf EjecutarCambiarMonedaVisual)
            ComandoSeleccionarMonedaEquivalente = New Command(Of ResumenMonedaVenta)(AddressOf EjecutarSeleccionarMonedaEquivalente)
            ComandoSeleccionarSugerencia = New Command(Of ProductoBusquedaLocal)(AddressOf EjecutarSeleccionarSugerencia)
            ComandoSumarCantidad = New Command(Of ItemCarritoVenta)(AddressOf EjecutarSumarCantidad)
            ComandoRestarCantidad = New Command(Of ItemCarritoVenta)(AddressOf EjecutarRestarCantidad)
            ComandoEliminarItem = New Command(Of ItemCarritoVenta)(AddressOf EjecutarEliminarItem)
            ComandoRestaurarPrecioListaItem = New Command(Of ItemCarritoVenta)(AddressOf EjecutarRestaurarPrecioListaItem)
        End Sub

#End Region

#Region "Inicialización y Selector de Moneda Visual"

        Public Async Function InicializarAsync() As Task
            OnPropertyChanged(NameOf(PuedeCobrar))
            OnPropertyChanged(NameOf(PuedeEditarPrecio))
            OnPropertyChanged(NameOf(EsPrecioSoloLectura))
            OnPropertyChanged(NameOf(NombreVendedorActivo))
            OnPropertyChanged(NameOf(CodigoCajaActiva))
            OnPropertyChanged(NameOf(FechaActualTexto))

            If Not _inicializado OrElse _configMonedas Is Nothing Then
                Await CargarMonedasYCorrelativoAsync()
                _inicializado = True
            Else
                Await ActualizarCorrelativoEstimadoAsync()
            End If

            RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
        End Function

        Private Async Function CargarMonedasYCorrelativoAsync() As Task
            TextoEstadoCarga = "Cargando monedas y tasas vigentes..."

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim resMonedas = Await _monedaServicio.ServicioObtenerConfiguracionActivaAsync(Token)
                    If resMonedas Is Nothing OrElse Not resMonedas.Exitoso OrElse resMonedas.Datos Is Nothing Then
                        MensajeAviso = If(String.IsNullOrWhiteSpace(resMonedas?.MensajeError),
                                          "No se pudieron cargar las monedas activas.",
                                          resMonedas.MensajeError)
                        Return
                    End If

                    _configMonedas = resMonedas.Datos

                    Dim resPolitica = Await _ventaServicio.ServicioObtenerPoliticaPreciosAsync(Token)
                    If resPolitica IsNot Nothing AndAlso resPolitica.Exitoso AndAlso resPolitica.Datos IsNot Nothing Then
                        _politicaPrecios = resPolitica.Datos
                    ElseIf _politicaPrecios Is Nothing Then
                        _politicaPrecios = New PaquetePoliticaPrecios()
                    End If

                    MainThread.BeginInvokeOnMainThread(Sub()
                                                           SincronizarMonedaVisualActiva()
                                                           RecalcularPreciosCarritoConTasasActuales()
                                                           ActualizarVistaProductosYCarrito()
                                                           RecalcularTotalesGlobales()
                                                       End Sub)

                    Await ConsultarCorrelativoEstimadoInternoAsync(Token)
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))
        End Function

        Private Sub SincronizarMonedaVisualActiva()
            If _configMonedas Is Nothing OrElse _configMonedas.MonedasActivas Is Nothing Then Return

            Dim codigoPrevio As String = If(_monedaVisualActiva?.CodigoMoneda, String.Empty).Trim()
            Dim monedaEncontrada = _configMonedas.MonedasActivas.FirstOrDefault(
                Function(m) String.Equals(m.CodigoMoneda.Trim(), codigoPrevio, StringComparison.OrdinalIgnoreCase))

            _monedaVisualActiva = If(monedaEncontrada, _configMonedas.MonedaPrincipal)

            MonedasSelector.Clear()
            For Each moneda In _configMonedas.MonedasActivas
                MonedasSelector.Add(New OpcionMonedaVisual With {
                    .CodigoMoneda = moneda.CodigoMoneda.Trim(),
                    .Descripcion = moneda.Descripcion.Trim(),
                    .Simbolo = moneda.Simbolo.Trim(),
                    .NumeroDecimales = moneda.NumeroDecimales,
                    .EsPrincipalSistema = moneda.EsPrincipal,
                    .EsSeleccionada = String.Equals(moneda.CodigoMoneda.Trim(), _monedaVisualActiva.CodigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase)
                })
            Next

            NotificarEtiquetasMonedaVisual()
        End Sub

        Private Sub EjecutarCambiarMonedaVisual(opcion As OpcionMonedaVisual)
            If opcion Is Nothing Then Return
            CambiarMonedaVisualPorCodigo(opcion.CodigoMoneda)
        End Sub

        Private Sub EjecutarSeleccionarMonedaEquivalente(resumen As ResumenMonedaVenta)
            If resumen Is Nothing Then Return
            CambiarMonedaVisualPorCodigo(resumen.CodigoMoneda)
        End Sub

        Private Sub CambiarMonedaVisualPorCodigo(codigoMoneda As String)
            If _configMonedas Is Nothing OrElse _configMonedas.MonedasActivas Is Nothing OrElse String.IsNullOrWhiteSpace(codigoMoneda) Then
                Return
            End If

            Dim nueva = _configMonedas.MonedasActivas.FirstOrDefault(
                Function(m) String.Equals(m.CodigoMoneda.Trim(), codigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase))

            If nueva Is Nothing Then Return

            If _monedaVisualActiva IsNot Nothing AndAlso
               String.Equals(_monedaVisualActiva.CodigoMoneda.Trim(), nueva.CodigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase) Then
                Return
            End If

            MensajeAviso = String.Empty
            _monedaVisualActiva = nueva

            For Each op In MonedasSelector
                op.EsSeleccionada = String.Equals(op.CodigoMoneda, nueva.CodigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase)
            Next

            NotificarEtiquetasMonedaVisual()
            ActualizarVistaProductosYCarrito()
            RecalcularTotalesGlobales()
        End Sub

        Private Sub NotificarEtiquetasMonedaVisual()
            OnPropertyChanged(NameOf(SimboloMonedaPrincipal))
            OnPropertyChanged(NameOf(SimboloMonedaVisual))
            OnPropertyChanged(NameOf(DecimalesMonedaVisual))
            OnPropertyChanged(NameOf(EtiquetaPrecioEntrada))
            OnPropertyChanged(NameOf(EtiquetaColumnaPrecio))
            OnPropertyChanged(NameOf(EtiquetaColumnaTotal))
            OnPropertyChanged(NameOf(EtiquetaTotalPagar))
            OnPropertyChanged(NameOf(MostrarTasaMonedaVisual))
            OnPropertyChanged(NameOf(TextoTasaMonedaVisual))
        End Sub

        Private Function ObtenerMonedaVisualSegura() As MonedaDb
            If _monedaVisualActiva IsNot Nothing Then
                Return _monedaVisualActiva
            End If
            Return _configMonedas?.MonedaPrincipal
        End Function

        Private Function ConvertirPrincipalAVisual(montoPrincipal As Decimal) As Decimal
            Dim monedaVisual = ObtenerMonedaVisualSegura()
            If monedaVisual Is Nothing OrElse monedaVisual.EsPrincipal Then
                Return Math.Round(montoPrincipal, ObtenerDecimalesPrincipal(), MidpointRounding.AwayFromZero)
            End If
            Return _conversor.ConvertirDesdePrincipal(montoPrincipal, monedaVisual)
        End Function

        Private Function ConvertirVisualAPrincipal(montoVisual As Decimal) As Decimal
            Dim monedaVisual = ObtenerMonedaVisualSegura()
            Dim monedaPrincipal = _configMonedas?.MonedaPrincipal

            If monedaVisual Is Nothing OrElse monedaPrincipal Is Nothing OrElse monedaVisual.EsPrincipal Then
                Return Math.Round(montoVisual, ObtenerDecimalesPrincipal(), MidpointRounding.AwayFromZero)
            End If

            Return _conversor.ConvertirAPrincipal(montoVisual, monedaVisual, monedaPrincipal)
        End Function

        Private Sub ActualizarVistaProductosYCarrito()
            Dim monedaVisual = ObtenerMonedaVisualSegura()
            If monedaVisual Is Nothing Then Return

            For Each prod In SugerenciasProductos
                AplicarMonedaVisualAProducto(prod, monedaVisual)
            Next

            If ProductoPreseleccionado IsNot Nothing Then
                AplicarMonedaVisualAProducto(ProductoPreseleccionado, monedaVisual)
                PrecioEntradaTexto = FormatearMontoVisual(ProductoPreseleccionado.PrecioUnitarioVisual, monedaVisual.NumeroDecimales)
                OnPropertyChanged(NameOf(ResumenPreseleccionado))
            End If

            For Each item In DetallesCarrito
                AplicarMonedaVisualAItem(item, monedaVisual)
            Next
        End Sub

        Private Sub AplicarMonedaVisualAProducto(producto As ProductoBusquedaLocal, monedaVisual As MonedaDb)
            If producto Is Nothing OrElse monedaVisual Is Nothing Then Return
            Dim precioVisual As Decimal = If(producto.MonedaOrigenReconocida,
                                             ConvertirPrincipalAVisual(producto.PrecioUnitarioPrincipal),
                                             0D)
            producto.ActualizarVistaMoneda(
                monedaVisual.CodigoMoneda,
                monedaVisual.Simbolo,
                monedaVisual.NumeroDecimales,
                precioVisual)
        End Sub

        Private Sub AplicarMonedaVisualAItem(item As ItemCarritoVenta, monedaVisual As MonedaDb)
            If item Is Nothing OrElse monedaVisual Is Nothing Then Return

            Dim precioVisual As Decimal = ConvertirPrincipalAVisual(item.PrecioUnitarioPrincipal)
            Dim totalVisual As Decimal = ConvertirPrincipalAVisual(item.TotalLineaPrincipal)

            item.ActualizarVistaMoneda(
                monedaVisual.CodigoMoneda,
                monedaVisual.Simbolo,
                monedaVisual.NumeroDecimales,
                precioVisual,
                totalVisual)
        End Sub

        Private Shared Function FormatearMontoVisual(monto As Decimal, decimales As Integer) As String
            Dim fmt As String = $"N{Math.Max(0, Math.Min(6, decimales))}"
            Return monto.ToString(fmt, CultureInfo.InvariantCulture)
        End Function

        Private Async Function ActualizarCorrelativoEstimadoAsync() As Task
            Using cts As New CancellationTokenSource(TimeSpan.FromSeconds(15))
                Await ConsultarCorrelativoEstimadoInternoAsync(cts.Token)
            End Using
        End Function

        Private Async Function ConsultarCorrelativoEstimadoInternoAsync(Token As CancellationToken) As Task
            Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()
            Dim resPrev = Await _correlativoServicio.ServicioPrevisualizarSiguienteAsync(
                New SolicitudCorrelativo With {
                    .ClaveTipo = TiposCorrelativo.PreVenta,
                    .CodigoUsuario = _sesionUsuario.CodigoUsuario,
                    .Localidad = _sesionUsuario.Localidad,
                    .IdDispositivo = idDispositivo
                },
                Token)

            If resPrev IsNot Nothing AndAlso resPrev.Exitoso AndAlso resPrev.Datos IsNot Nothing Then
                MainThread.BeginInvokeOnMainThread(Sub()
                                                       NumeroVentaEstimado = resPrev.Datos.NumeroFormateado
                                                   End Sub)
            End If
        End Function

#End Region

#Region "Búsqueda Rápida y Captura de Productos"

        Private Async Sub IniciarBusquedaConRetardo(texto As String)
            _ctsBusqueda?.Cancel()
            _ctsBusqueda?.Dispose()
            _ctsBusqueda = Nothing

            Dim limpio As String = If(texto, String.Empty).Trim()
            If limpio.Length < 2 Then
                SugerenciasProductos.Clear()
                MostrarSugerencias = False
                Return
            End If

            Dim ctsLocal As New CancellationTokenSource()
            _ctsBusqueda = ctsLocal

            Try
                Await Task.Delay(220, ctsLocal.Token)
                Dim res = Await _ventaServicio.ServicioBuscarProductosAsync(limpio, ctsLocal.Token)
                If ctsLocal.IsCancellationRequested Then Return

                MainThread.BeginInvokeOnMainThread(Sub()
                                                       SugerenciasProductos.Clear()
                                                       If res IsNot Nothing AndAlso res.Exitoso AndAlso res.Datos IsNot Nothing Then
                                                           For Each prod In res.Datos
                                                               PrepararPrecioProductoEnPrincipal(prod)
                                                               SugerenciasProductos.Add(prod)
                                                           Next
                                                       End If
                                                       MostrarSugerencias = SugerenciasProductos.Count > 0
                                                   End Sub)
            Catch ex As OperationCanceledException
            Catch
            End Try
        End Sub

        Public Async Function ProcesarEnterBusquedaAsync() As Task
            If Busy Then Return
            MensajeAviso = String.Empty

            Dim entrada As String = If(TextoBusquedaProducto, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(entrada) Then Return

            _ctsBusqueda?.Cancel()

            Using cts As New CancellationTokenSource(TimeSpan.FromSeconds(10))
                Dim resExacto = Await _ventaServicio.ServicioBuscarProductoExactoAsync(entrada, cts.Token)
                If resExacto IsNot Nothing AndAlso resExacto.Exitoso AndAlso resExacto.Datos IsNot Nothing Then
                    Dim prodExacto = resExacto.Datos
                    PrepararPrecioProductoEnPrincipal(prodExacto)

                    If Not prodExacto.MonedaOrigenReconocida Then
                        MensajeAviso = $"No se puede vender '{prodExacto.Descripcion}': {prodExacto.MensajeMonedaError}"
                        Return
                    End If

                    MostrarSugerencias = False
                    SugerenciasProductos.Clear()

                    If ModoEscaneoRapido Then
                        AgregarProductoAlCarrito(prodExacto, 1D, Nothing)
                        LimpiarEntradaProducto()
                        RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
                    Else
                        PreseleccionarProductoEnBarra(prodExacto)
                    End If
                    Return
                End If

                Dim resLista = Await _ventaServicio.ServicioBuscarProductosAsync(entrada, cts.Token)
                SugerenciasProductos.Clear()
                If resLista IsNot Nothing AndAlso resLista.Exitoso AndAlso resLista.Datos IsNot Nothing Then
                    For Each prod In resLista.Datos
                        PrepararPrecioProductoEnPrincipal(prod)
                        SugerenciasProductos.Add(prod)
                    Next
                End If

                If SugerenciasProductos.Count = 1 Then
                    Dim unico = SugerenciasProductos(0)
                    If Not unico.MonedaOrigenReconocida Then
                        MensajeAviso = $"No se puede vender '{unico.Descripcion}': {unico.MensajeMonedaError}"
                        Return
                    End If

                    MostrarSugerencias = False
                    SugerenciasProductos.Clear()

                    If ModoEscaneoRapido Then
                        AgregarProductoAlCarrito(unico, 1D, Nothing)
                        LimpiarEntradaProducto()
                        RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
                    Else
                        PreseleccionarProductoEnBarra(unico)
                    End If
                    Return
                End If

                MostrarSugerencias = SugerenciasProductos.Count > 0
                If SugerenciasProductos.Count = 0 Then
                    MensajeAviso = $"No se encontró ningún producto activo para '{entrada}'."
                End If
            End Using
        End Function

        Private Sub EjecutarSeleccionarSugerencia(producto As ProductoBusquedaLocal)
            If producto Is Nothing Then Return
            MensajeAviso = String.Empty

            If Not producto.MonedaOrigenReconocida Then
                MensajeAviso = $"No se puede vender '{producto.Descripcion}': {producto.MensajeMonedaError}"
                Return
            End If

            MostrarSugerencias = False
            SugerenciasProductos.Clear()

            If ModoEscaneoRapido Then
                AgregarProductoAlCarrito(producto, 1D, Nothing)
                LimpiarEntradaProducto()
                RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
            Else
                PreseleccionarProductoEnBarra(producto)
            End If
        End Sub

        Private Sub PreseleccionarProductoEnBarra(producto As ProductoBusquedaLocal)
            Dim monedaVisual = ObtenerMonedaVisualSegura()
            If monedaVisual IsNot Nothing Then
                AplicarMonedaVisualAProducto(producto, monedaVisual)
            End If

            ProductoPreseleccionado = producto
            CantidadEntradaTexto = "1"
            PrecioEntradaTexto = FormatearMontoVisual(producto.PrecioUnitarioVisual, DecimalesMonedaVisual)
            RaiseEvent SolicitarFocoCantidad(Me, EventArgs.Empty)
        End Sub

        Public Sub EjecutarAgregarDesdeBarra()
            MensajeAviso = String.Empty

            If ProductoPreseleccionado Is Nothing Then
                If SugerenciasProductos.Count > 0 Then
                    PreseleccionarProductoEnBarra(SugerenciasProductos(0))
                Else
                    MensajeAviso = "Seleccione o busque un producto antes de agregar."
                    RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
                    Return
                End If
            End If

            Dim cantidad As Decimal = ParsearNumeroPositivo(CantidadEntradaTexto, 4)
            If cantidad <= 0D Then
                MensajeAviso = "Ingrese una cantidad válida mayor a cero."
                RaiseEvent SolicitarFocoCantidad(Me, EventArgs.Empty)
                Return
            End If

            Dim precioManualPrincipalValidado As Decimal? = Nothing

            If PuedeEditarPrecio AndAlso Not String.IsNullOrWhiteSpace(PrecioEntradaTexto) Then
                Dim decimalesVisual As Integer = DecimalesMonedaVisual
                Dim precioVisualIngresado As Decimal = ParsearNumeroPositivo(PrecioEntradaTexto, decimalesVisual)

                If precioVisualIngresado <= 0D Then
                    MensajeAviso = "Ingrese un precio de venta válido mayor a cero."
                    RaiseEvent SolicitarFocoPrecioEntrada(Me, EventArgs.Empty)
                    Return
                End If

                Dim precioVisualRedondeado As Decimal = Math.Round(precioVisualIngresado, decimalesVisual, MidpointRounding.AwayFromZero)
                Dim precioListaVisual As Decimal = Math.Round(ProductoPreseleccionado.PrecioUnitarioVisual, decimalesVisual, MidpointRounding.AwayFromZero)

                If precioVisualRedondeado <> precioListaVisual Then
                    Dim precioPrincipalSolicitado As Decimal = ConvertirVisualAPrincipal(precioVisualRedondeado)
                    Dim eval = _calculadoraPrecio.EvaluarPrecioVenta(
                        ProductoPreseleccionado.CostoPoliticaPrincipal,
                        precioPrincipalSolicitado,
                        ProductoPreseleccionado.CodigoDepartamento,
                        ObtenerPaquetePoliticaSeguro(),
                        ObtenerDecimalesPrincipal(),
                        SimboloMonedaPrincipal)

                    If Not eval.EsValido Then
                        MensajeAviso = ConstruirMensajeErrorPrecioEnMonedaVisual(eval, precioVisualRedondeado)
                        RaiseEvent SolicitarFocoPrecioEntrada(Me, EventArgs.Empty)
                        Return
                    End If

                    precioManualPrincipalValidado = eval.PrecioCalculado
                End If
            End If

            AgregarProductoAlCarrito(ProductoPreseleccionado, cantidad, precioManualPrincipalValidado)
            LimpiarEntradaProducto()
            RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
        End Sub

        Private Sub AgregarProductoAlCarrito(producto As ProductoBusquedaLocal,
                                             cantidad As Decimal,
                                             precioManualPrincipalValidado As Decimal?)
            If producto Is Nothing OrElse cantidad <= 0D Then Return

            If Not producto.MonedaOrigenReconocida Then
                MensajeAviso = $"No se puede agregar '{producto.Descripcion}': {producto.MensajeMonedaError}"
                Return
            End If

            Dim paquetePolitica = ObtenerPaquetePoliticaSeguro()
            Dim politicaActiva = paquetePolitica.PoliticaActiva
            Dim monedaVisual = ObtenerMonedaVisualSegura()
            Dim precioFinalPrincipal As Decimal = If(precioManualPrincipalValidado.HasValue, precioManualPrincipalValidado.Value, producto.PrecioUnitarioPrincipal)
            Dim esManual As Boolean = precioManualPrincipalValidado.HasValue
            Dim porcentajeFinal As Decimal = If(esManual,
                                                _calculadoraPrecio.CalcularPorcentajeDesdePrecio(producto.CostoPoliticaPrincipal, precioFinalPrincipal, politicaActiva),
                                                producto.PorcentajeGananciaActual)

            Dim existente = DetallesCarrito.FirstOrDefault(Function(x) String.Equals(x.CodigoProducto, producto.Codigo, StringComparison.OrdinalIgnoreCase))

            If existente IsNot Nothing Then
                existente.Cantidad += cantidad
                If esManual Then
                    existente.PrecioUnitarioPrincipal = precioFinalPrincipal
                    existente.PorcentajeGananciaAplicado = porcentajeFinal
                    existente.PrecioEditadoManualmente = True
                    existente.FormulaPoliticaAplicada = politicaActiva.FormulaCalculo
                    existente.RecalcularLinea()
                End If
                AplicarMonedaVisualAItem(existente, monedaVisual)
            Else
                Dim nuevo As New ItemCarritoVenta With {
                    .NumeroLinea = DetallesCarrito.Count + 1,
                    .CodigoProducto = producto.Codigo,
                    .CodigoDepartamento = producto.CodigoDepartamento,
                    .DescripcionProducto = producto.Descripcion,
                    .Marca = producto.Marca,
                    .Presentacion = producto.Presentacion,
                    .ExistenciaDisponible = producto.ExistenciaDisponible,
                    .PorcentajeImpuesto = producto.PorcentajeImpuesto,
                    .SimboloPrincipal = SimboloMonedaPrincipal,
                    .CodigoMonedaProductoErp = producto.CodigoMonedaProducto,
                    .CodigoMonedaOrigen = producto.CodigoMonedaResuelta,
                    .SimboloMonedaOrigen = producto.SimboloMonedaOrigen,
                    .NumeroDecimalesOrigen = producto.NumeroDecimalesOrigen,
                    .PrecioUnitarioOrigen = producto.PrecioUnitarioOrigen,
                    .CostoPoliticaOrigen = producto.CostoPoliticaOrigen,
                    .CostoPoliticaPrincipal = producto.CostoPoliticaPrincipal,
                    .PrecioListaPrincipal = producto.PrecioUnitarioPrincipal,
                    .PorcentajeMinimoDepartamento = producto.PorcentajeMinimoDepartamento,
                    .PorcentajeGananciaAplicado = porcentajeFinal,
                    .FormulaPoliticaAplicada = politicaActiva.FormulaCalculo,
                    .PrecioEditadoManualmente = esManual,
                    .EsMonedaOrigenDistinta = producto.EsMonedaOrigenDistinta,
                    .PrecioUnitarioPrincipal = precioFinalPrincipal,
                    .Cantidad = cantidad
                }
                nuevo.RecalcularLinea()
                AplicarMonedaVisualAItem(nuevo, monedaVisual)
                DetallesCarrito.Add(nuevo)
            End If

            RecalcularTotalesGlobales()
        End Sub

        Private Sub LimpiarEntradaProducto()
            _ctsBusqueda?.Cancel()
            ProductoPreseleccionado = Nothing
            _textoBusquedaProducto = String.Empty
            OnPropertyChanged(NameOf(TextoBusquedaProducto))
            CantidadEntradaTexto = "1"
            PrecioEntradaTexto = String.Empty
            SugerenciasProductos.Clear()
            MostrarSugerencias = False
        End Sub

        Private Function ObtenerDecimalesPrincipal() As Integer
            Return If(_configMonedas?.MonedaPrincipal?.NumeroDecimales, 2)
        End Function

        Private Function ObtenerPaquetePoliticaSeguro() As PaquetePoliticaPrecios
            If _politicaPrecios Is Nothing Then
                _politicaPrecios = New PaquetePoliticaPrecios()
            End If
            If _politicaPrecios.PoliticaActiva Is Nothing Then
                _politicaPrecios.PoliticaActiva = New PoliticaPrecioDb()
            End If
            Return _politicaPrecios
        End Function

        Private Sub PrepararPrecioProductoEnPrincipal(producto As ProductoBusquedaLocal)
            If producto Is Nothing Then Return

            Dim paquetePolitica = ObtenerPaquetePoliticaSeguro()
            Dim politicaActiva = paquetePolitica.PoliticaActiva

            Dim conversionPrecio = _conversor.ConvertirPrecioProductoAPrincipal(
                producto.PrecioUnitarioOrigen,
                producto.CodigoMonedaProducto,
                _configMonedas)

            producto.SimboloPrincipal = SimboloMonedaPrincipal
            producto.MonedaOrigenReconocida = conversionPrecio.MonedaReconocida
            producto.EsMonedaOrigenDistinta = conversionPrecio.MonedaReconocida AndAlso Not conversionPrecio.EsMismaMonedaPrincipal
            producto.CodigoMonedaResuelta = conversionPrecio.CodigoMonedaOrigen
            producto.SimboloMonedaOrigen = conversionPrecio.SimboloMonedaOrigen
            producto.NumeroDecimalesOrigen = conversionPrecio.NumeroDecimalesOrigen
            producto.MensajeMonedaError = conversionPrecio.MensajeError
            producto.PrecioUnitarioPrincipal = If(conversionPrecio.MonedaReconocida, conversionPrecio.PrecioEnPrincipal, 0D)

            Dim costoOrigen As Decimal = _calculadoraPrecio.SeleccionarCostoSegunPolitica(producto, politicaActiva)
            producto.CostoPoliticaOrigen = costoOrigen

            If conversionPrecio.MonedaReconocida AndAlso costoOrigen > 0D Then
                Dim conversionCosto = _conversor.ConvertirPrecioProductoAPrincipal(
                    costoOrigen,
                    producto.CodigoMonedaProducto,
                    _configMonedas)
                producto.CostoPoliticaPrincipal = If(conversionCosto.MonedaReconocida, conversionCosto.PrecioEnPrincipal, 0D)
            Else
                producto.CostoPoliticaPrincipal = 0D
            End If

            producto.PorcentajeMinimoDepartamento = _calculadoraPrecio.ResolverPorcentajeMinimoDepartamento(
                producto.CodigoDepartamento,
                paquetePolitica)

            producto.PorcentajeGananciaActual = _calculadoraPrecio.CalcularPorcentajeDesdePrecio(
                producto.CostoPoliticaPrincipal,
                producto.PrecioUnitarioPrincipal,
                politicaActiva)

            Dim monedaVisual = ObtenerMonedaVisualSegura()
            If monedaVisual IsNot Nothing Then
                AplicarMonedaVisualAProducto(producto, monedaVisual)
            End If
        End Sub

#End Region

#Region "Edición Directa de Precio en Carrito y Totales Dinámicos"

        Public Sub ConfirmarEdicionPrecioItem(item As ItemCarritoVenta)
            If item Is Nothing Then Return

            If Not PuedeEditarPrecio Then
                item.SincronizarTextoPrecio()
                Return
            End If

            Dim monedaVisual = ObtenerMonedaVisualSegura()
            Dim decimalesVisual As Integer = DecimalesMonedaVisual
            Dim nuevoPrecioVisual As Decimal = ParsearNumeroPositivo(item.PrecioEdicionTexto, decimalesVisual)

            If nuevoPrecioVisual <= 0D Then
                MensajeAviso = $"El precio de '{item.DescripcionProducto}' debe ser un número mayor a cero."
                item.SincronizarTextoPrecio()
                Return
            End If

            Dim nuevoVisualRedondeado As Decimal = Math.Round(nuevoPrecioVisual, decimalesVisual, MidpointRounding.AwayFromZero)
            Dim actualVisualRedondeado As Decimal = Math.Round(item.PrecioUnitarioVisual, decimalesVisual, MidpointRounding.AwayFromZero)

            If nuevoVisualRedondeado = actualVisualRedondeado Then
                item.SincronizarTextoPrecio()
                Return
            End If

            Dim paquetePolitica = ObtenerPaquetePoliticaSeguro()
            Dim listaVisualRedondeado As Decimal = Math.Round(ConvertirPrincipalAVisual(item.PrecioListaPrincipal), decimalesVisual, MidpointRounding.AwayFromZero)

            If nuevoVisualRedondeado = listaVisualRedondeado Then
                MensajeAviso = String.Empty
                item.PrecioEditadoManualmente = False
                item.PrecioUnitarioPrincipal = item.PrecioListaPrincipal
                item.PorcentajeGananciaAplicado = _calculadoraPrecio.CalcularPorcentajeDesdePrecio(
                    item.CostoPoliticaPrincipal,
                    item.PrecioListaPrincipal,
                    paquetePolitica.PoliticaActiva)
                item.RecalcularLinea()
                AplicarMonedaVisualAItem(item, monedaVisual)
                RecalcularTotalesGlobales()
                Return
            End If

            Dim nuevoPrecioPrincipal As Decimal = ConvertirVisualAPrincipal(nuevoVisualRedondeado)
            Dim eval = _calculadoraPrecio.EvaluarPrecioVenta(
                item.CostoPoliticaPrincipal,
                nuevoPrecioPrincipal,
                item.CodigoDepartamento,
                paquetePolitica,
                ObtenerDecimalesPrincipal(),
                SimboloMonedaPrincipal)

            If Not eval.EsValido Then
                MensajeAviso = $"{item.DescripcionProducto}: {ConstruirMensajeErrorPrecioEnMonedaVisual(eval, nuevoVisualRedondeado)}"
                item.SincronizarTextoPrecio()
                Return
            End If

            MensajeAviso = String.Empty
            item.PrecioUnitarioPrincipal = eval.PrecioCalculado
            item.PorcentajeGananciaAplicado = eval.PorcentajeAplicado
            item.PorcentajeMinimoDepartamento = eval.PorcentajeMinimoPermitido
            item.FormulaPoliticaAplicada = eval.FormulaAplicada
            item.PrecioEditadoManualmente = True
            item.RecalcularLinea()
            AplicarMonedaVisualAItem(item, monedaVisual)

            RecalcularTotalesGlobales()
        End Sub

        Private Function ConstruirMensajeErrorPrecioEnMonedaVisual(eval As ResultadoCalculoPrecio, precioVisualIngresado As Decimal) As String
            If eval Is Nothing Then
                Return "El precio ingresado no es válido."
            End If

            If eval.PrecioMinimoPermitido <= 0D Then
                Return eval.MensajeError
            End If

            Dim monedaVisual = ObtenerMonedaVisualSegura()
            If monedaVisual Is Nothing OrElse monedaVisual.EsPrincipal Then
                Return eval.MensajeError
            End If

            Dim minimoVisual As Decimal = ConvertirPrincipalAVisual(eval.PrecioMinimoPermitido)
            Dim fmt As String = $"N{Math.Max(0, Math.Min(6, monedaVisual.NumeroDecimales))}"
            Return $"El precio ingresado ({monedaVisual.Simbolo} {precioVisualIngresado.ToString(fmt, CultureInfo.InvariantCulture)}) está por debajo del mínimo autorizado ({monedaVisual.Simbolo} {minimoVisual.ToString(fmt, CultureInfo.InvariantCulture)})."
        End Function

        Private Sub EjecutarRestaurarPrecioListaItem(item As ItemCarritoVenta)
            If item Is Nothing Then Return
            MensajeAviso = String.Empty

            Dim paquetePolitica = ObtenerPaquetePoliticaSeguro()
            item.PrecioEditadoManualmente = False
            item.PrecioUnitarioPrincipal = item.PrecioListaPrincipal
            item.PorcentajeGananciaAplicado = _calculadoraPrecio.CalcularPorcentajeDesdePrecio(
                item.CostoPoliticaPrincipal,
                item.PrecioListaPrincipal,
                paquetePolitica.PoliticaActiva)
            item.RecalcularLinea()
            AplicarMonedaVisualAItem(item, ObtenerMonedaVisualSegura())

            RecalcularTotalesGlobales()
        End Sub

        Private Sub RecalcularPreciosCarritoConTasasActuales()
            If _configMonedas Is Nothing OrElse _configMonedas.MonedaPrincipal Is Nothing Then Return

            Dim decimales As Integer = ObtenerDecimalesPrincipal()
            Dim paquetePolitica = ObtenerPaquetePoliticaSeguro()
            Dim politicaActiva = paquetePolitica.PoliticaActiva
            Dim monedaVisual = ObtenerMonedaVisualSegura()

            For Each item In DetallesCarrito
                item.SimboloPrincipal = SimboloMonedaPrincipal
                item.PorcentajeMinimoDepartamento = _calculadoraPrecio.ResolverPorcentajeMinimoDepartamento(item.CodigoDepartamento, paquetePolitica)
                item.FormulaPoliticaAplicada = politicaActiva.FormulaCalculo

                Dim convCosto = _conversor.ConvertirPrecioProductoAPrincipal(item.CostoPoliticaOrigen, item.CodigoMonedaProductoErp, _configMonedas)
                If convCosto.MonedaReconocida Then
                    item.CostoPoliticaPrincipal = convCosto.PrecioEnPrincipal
                End If

                Dim convPrecioLista = _conversor.ConvertirPrecioProductoAPrincipal(item.PrecioUnitarioOrigen, item.CodigoMonedaProductoErp, _configMonedas)
                If convPrecioLista.MonedaReconocida Then
                    item.CodigoMonedaOrigen = convPrecioLista.CodigoMonedaOrigen
                    item.SimboloMonedaOrigen = convPrecioLista.SimboloMonedaOrigen
                    item.NumeroDecimalesOrigen = convPrecioLista.NumeroDecimalesOrigen
                    item.EsMonedaOrigenDistinta = Not convPrecioLista.EsMismaMonedaPrincipal
                    item.PrecioListaPrincipal = convPrecioLista.PrecioEnPrincipal
                End If

                If item.PrecioEditadoManualmente AndAlso item.CostoPoliticaPrincipal > 0D Then
                    Dim eval = _calculadoraPrecio.EvaluarPrecioVenta(
                        item.CostoPoliticaPrincipal,
                        item.PrecioUnitarioPrincipal,
                        item.CodigoDepartamento,
                        paquetePolitica,
                        decimales,
                        SimboloMonedaPrincipal)

                    If Not eval.EsValido AndAlso eval.PrecioMinimoPermitido > 0D Then
                        item.PrecioUnitarioPrincipal = eval.PrecioMinimoPermitido
                        item.PorcentajeGananciaAplicado = item.PorcentajeMinimoDepartamento
                    Else
                        item.PorcentajeGananciaAplicado = eval.PorcentajeAplicado
                    End If
                ElseIf convPrecioLista.MonedaReconocida Then
                    item.PrecioUnitarioPrincipal = convPrecioLista.PrecioEnPrincipal
                    item.PorcentajeGananciaAplicado = _calculadoraPrecio.CalcularPorcentajeDesdePrecio(
                        item.CostoPoliticaPrincipal,
                        item.PrecioUnitarioPrincipal,
                        politicaActiva)
                End If

                item.RecalcularLinea()
                AplicarMonedaVisualAItem(item, monedaVisual)
            Next
        End Sub

        Private Sub EjecutarSumarCantidad(item As ItemCarritoVenta)
            If item Is Nothing Then Return
            item.Cantidad += 1D
            AplicarMonedaVisualAItem(item, ObtenerMonedaVisualSegura())
            RecalcularTotalesGlobales()
        End Sub

        Private Sub EjecutarRestarCantidad(item As ItemCarritoVenta)
            If item Is Nothing Then Return
            If item.Cantidad <= 1D Then
                EjecutarEliminarItem(item)
                Return
            End If
            item.Cantidad -= 1D
            AplicarMonedaVisualAItem(item, ObtenerMonedaVisualSegura())
            RecalcularTotalesGlobales()
        End Sub

        Private Sub EjecutarEliminarItem(item As ItemCarritoVenta)
            If item Is Nothing Then Return
            DetallesCarrito.Remove(item)
            RenumerarLineas()
            RecalcularTotalesGlobales()
        End Sub

        Private Sub RenumerarLineas()
            For i As Integer = 0 To DetallesCarrito.Count - 1
                DetallesCarrito(i).NumeroLinea = i + 1
            Next
        End Sub

        Public Sub RecalcularTotalesGlobales()
            Dim subCalc As Decimal = DetallesCarrito.Sum(Function(x) x.SubtotalPrincipal)
            Dim impCalc As Decimal = DetallesCarrito.Sum(Function(x) x.ImpuestoPrincipal)
            Dim totCalc As Decimal = DetallesCarrito.Sum(Function(x) x.TotalLineaPrincipal)

            SubtotalPrincipal = Math.Round(subCalc, 2, MidpointRounding.AwayFromZero)
            ImpuestoPrincipal = Math.Round(impCalc, 2, MidpointRounding.AwayFromZero)
            TotalPrincipal = Math.Round(totCalc, 2, MidpointRounding.AwayFromZero)

            _subtotalVisual = ConvertirPrincipalAVisual(SubtotalPrincipal)
            _impuestoVisual = ConvertirPrincipalAVisual(ImpuestoPrincipal)
            _totalVisual = ConvertirPrincipalAVisual(TotalPrincipal)

            OnPropertyChanged(NameOf(SubtotalVisualFormateado))
            OnPropertyChanged(NameOf(ImpuestoVisualFormateado))
            OnPropertyChanged(NameOf(TotalVisualFormateado))
            OnPropertyChanged(NameOf(TotalArticulosTexto))
            OnPropertyChanged(NameOf(TieneItems))
            ComandoGuardarVenta?.NotificarCambios()
            ComandoGuardarYCobrar?.NotificarCambios()

            TotalesPorMoneda.Clear()
            If _configMonedas Is Nothing OrElse _configMonedas.MonedasActivas Is Nothing Then Return

            Dim codigoVisual As String = If(ObtenerMonedaVisualSegura()?.CodigoMoneda, String.Empty).Trim()

            For Each moneda In _configMonedas.MonedasActivas
                If String.Equals(moneda.CodigoMoneda.Trim(), codigoVisual, StringComparison.OrdinalIgnoreCase) Then
                    Continue For
                End If

                Dim equivalente As Decimal = If(moneda.EsPrincipal,
                                                TotalPrincipal,
                                                _conversor.ConvertirDesdePrincipal(TotalPrincipal, moneda))

                TotalesPorMoneda.Add(New ResumenMonedaVenta With {
                    .CodigoMoneda = moneda.CodigoMoneda,
                    .Descripcion = moneda.Descripcion,
                    .Simbolo = moneda.Simbolo,
                    .EsPrincipal = moneda.EsPrincipal,
                    .FactorCambio = moneda.FactorCambio,
                    .OperacionHaciaPrincipal = moneda.OperacionHaciaPrincipal,
                    .NumeroDecimales = moneda.NumeroDecimales,
                    .TotalEquivalente = equivalente
                })
            Next
        End Sub

#End Region

#Region "Cliente, Limpieza y Guardado (Vendedor vs. Mixto)"

        Private Async Sub EjecutarBuscarCliente()
            If Busy Then Return
            MensajeAviso = String.Empty

            Dim cedula As String = If(CedulaCliente, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(cedula) Then
                NombreCliente = "CLIENTE CONTADO"
                TelefonoCliente = String.Empty
                Return
            End If

            TextoEstadoCarga = "Buscando cliente..."

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim res = Await _ventaServicio.ServicioBuscarClienteAsync(cedula, Token)
                    If res Is Nothing OrElse Not res.Exitoso Then
                        MensajeAviso = If(String.IsNullOrWhiteSpace(res?.MensajeError), "No se pudo consultar el cliente.", res.MensajeError)
                        Return
                    End If

                    If res.Datos Is Nothing Then
                        MensajeAviso = $"Cliente '{cedula}' no registrado. Puede ingresar nombre y teléfono manualmente."
                        Return
                    End If

                    MainThread.BeginInvokeOnMainThread(Sub()
                                                           CedulaCliente = res.Datos.Cedula
                                                           NombreCliente = If(String.IsNullOrWhiteSpace(res.Datos.Nombre), "CLIENTE CONTADO", res.Datos.Nombre)
                                                           TelefonoCliente = res.Datos.Telefono
                                                       End Sub)
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))
        End Sub

        Private Async Sub EjecutarRecargarConfiguracion()
            If Busy Then Return
            Await CargarMonedasYCorrelativoAsync()
        End Sub

        Private Async Sub EjecutarLimpiarVenta()
            If DetallesCarrito.Count > 0 Then
                Dim confirmar As Boolean = Await _dialogService.ConfirmarAsync(
                    "Se limpiarán todos los productos cargados en la venta actual. ¿Deseas continuar?",
                    "Nueva Venta")
                If Not confirmar Then Return
            End If

            ReiniciarFormularioVenta()
            RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
        End Sub

        Private Async Sub EjecutarGuardarSoloVenta()
            Await OrquestadorGuardarVentaAsync(False)
        End Sub

        Private Async Sub EjecutarGuardarYCobrar()
            If Not PuedeCobrar Then Return
            Await OrquestadorGuardarVentaAsync(True)
        End Sub

        Private Async Function OrquestadorGuardarVentaAsync(abrirCobroAlGuardar As Boolean) As Task
            If Busy Then Return
            MensajeAviso = String.Empty

            If DetallesCarrito.Count = 0 Then
                MensajeAviso = "Debe agregar al menos un producto para guardar la venta."
                Return
            End If

            If Not _sesionCaja.TieneCajaActiva OrElse Not _sesionCaja.IdAperturaActiva.HasValue Then
                MensajeAviso = "No tienes una caja abierta activa en este equipo."
                Return
            End If

            If _configMonedas Is Nothing OrElse _configMonedas.MonedaPrincipal Is Nothing Then
                MensajeAviso = "No se encontró la configuración de monedas activas."
                Return
            End If

            If EsCredito AndAlso String.IsNullOrWhiteSpace(CedulaCliente) Then
                MensajeAviso = "Para una venta a crédito debes indicar la cédula o RIF del cliente."
                Return
            End If

            RecalcularTotalesGlobales()
            TextoEstadoCarga = If(abrirCobroAlGuardar, "Guardando venta para cobrar...", "Guardando venta para caja...")

            Dim ventaGuardada As ResultadoGuardarVenta = Nothing

            Await EjecutarOrquestador(
                Async Function(Token)
                    Dim idDispositivo As String = Await _storage.ObtenerGenerarIdDispositivoAsync()

                    Dim snapshotTodasMonedas As New List(Of DatosSnapshotTasaVenta)()
                    For Each moneda In _configMonedas.MonedasActivas
                        Dim totalEq As Decimal = If(moneda.EsPrincipal,
                                                    TotalPrincipal,
                                                    _conversor.ConvertirDesdePrincipal(TotalPrincipal, moneda))
                        snapshotTodasMonedas.Add(New DatosSnapshotTasaVenta With {
                            .CodigoMoneda = moneda.CodigoMoneda,
                            .FactorCambio = moneda.FactorCambio,
                            .OperacionHaciaPrincipal = moneda.OperacionHaciaPrincipal,
                            .TotalEquivalente = totalEq
                        })
                    Next

                    Dim datos As New DatosGuardarVenta With {
                        .IdAperturaCaja = _sesionCaja.IdAperturaActiva.Value,
                        .CodigoVendedor = _sesionUsuario.CodigoUsuario,
                        .NombreVendedor = _sesionUsuario.NombreCompleto,
                        .Localidad = _sesionUsuario.Localidad,
                        .IdDispositivo = idDispositivo,
                        .CedulaCliente = If(CedulaCliente, String.Empty).Trim(),
                        .NombreCliente = If(String.IsNullOrWhiteSpace(NombreCliente), "CLIENTE CONTADO", NombreCliente.Trim()),
                        .TelefonoCliente = If(TelefonoCliente, String.Empty).Trim(),
                        .TipoCondicion = If(EsCredito, "CREDITO", "CONTADO"),
                        .CodigoMonedaPrincipal = _configMonedas.MonedaPrincipal.CodigoMoneda,
                        .SubtotalPrincipal = SubtotalPrincipal,
                        .ImpuestoPrincipal = ImpuestoPrincipal,
                        .TotalPrincipal = TotalPrincipal,
                        .Observacion = If(Observacion, String.Empty).Trim(),
                        .Detalles = DetallesCarrito.Select(Function(d) New DatosDetalleGuardarVenta With {
                            .NumeroLinea = d.NumeroLinea,
                            .CodigoProducto = d.CodigoProducto,
                            .CodigoDepartamento = d.CodigoDepartamento,
                            .DescripcionProducto = d.DescripcionProducto,
                            .Marca = d.Marca,
                            .Presentacion = d.Presentacion,
                            .Cantidad = d.Cantidad,
                            .CostoUnitarioPrincipal = d.CostoPoliticaPrincipal,
                            .PrecioUnitarioPrincipal = d.PrecioUnitarioPrincipal,
                            .PorcentajeGananciaAplicado = d.PorcentajeGananciaAplicado,
                            .PorcentajeMinimoDepartamento = d.PorcentajeMinimoDepartamento,
                            .PrecioEditadoManualmente = d.PrecioEditadoManualmente,
                            .FormulaPoliticaAplicada = d.FormulaPoliticaAplicada,
                            .PorcentajeImpuesto = d.PorcentajeImpuesto,
                            .SubtotalPrincipal = d.SubtotalPrincipal,
                            .ImpuestoPrincipal = d.ImpuestoPrincipal,
                            .TotalLineaPrincipal = d.TotalLineaPrincipal
                        }).ToList(),
                        .TasasSnapshot = snapshotTodasMonedas
                    }

                    Dim res = Await _ventaServicio.ServicioGuardarVentaAsync(datos, Token)
                    If res Is Nothing OrElse Not res.Exitoso OrElse res.Datos Is Nothing Then
                        MensajeAviso = If(String.IsNullOrWhiteSpace(res?.MensajeError), "No se pudo guardar la venta.", res.MensajeError)
                        Return
                    End If

                    ventaGuardada = res.Datos
                End Function,
                Sub(Mensaje, Titulo) _dialogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dialogService.MostrarErrorAsync(Mensaje, Titulo))

            If ventaGuardada Is Nothing Then Return

            ReiniciarFormularioVenta()
            Await ActualizarCorrelativoEstimadoAsync()

            If abrirCobroAlGuardar AndAlso PuedeCobrar Then
                _messenger.Enviar(New VentaListaParaCobroMensaje With {
                    .IdVenta = ventaGuardada.IdVenta,
                    .NumeroVenta = ventaGuardada.NumeroVenta,
                    .TotalPrincipal = ventaGuardada.TotalPrincipal,
                    .CodigoMonedaPrincipal = ventaGuardada.CodigoMonedaPrincipal
                })
                Await _dialogService.MostrarInformacionAsync(
                    $"Venta {ventaGuardada.NumeroVenta} guardada correctamente. Lista para pasar al módulo de cobro.",
                    "Venta Lista para Cobrar")
            Else
                Await _dialogService.MostrarInformacionAsync(
                    $"Venta {ventaGuardada.NumeroVenta} enviada a caja correctamente.",
                    "Venta Guardada")
            End If

            RaiseEvent SolicitarFocoBuscador(Me, EventArgs.Empty)
        End Function

        Private Sub ReiniciarFormularioVenta()
            DetallesCarrito.Clear()
            LimpiarEntradaProducto()
            CedulaCliente = String.Empty
            NombreCliente = "CLIENTE CONTADO"
            TelefonoCliente = String.Empty
            EsCredito = False
            Observacion = String.Empty
            MensajeAviso = String.Empty
            RecalcularTotalesGlobales()
        End Sub

        Private Shared Function ParsearNumeroPositivo(texto As String, Optional decimalesPermitidos As Integer = 2) As Decimal
            Dim limpio As String = If(texto, String.Empty).Trim().Replace(" ", String.Empty)
            If String.IsNullOrWhiteSpace(limpio) Then Return 0D

            Dim ultPunto As Integer = limpio.LastIndexOf("."c)
            Dim ultComa As Integer = limpio.LastIndexOf(","c)

            If ultPunto >= 0 AndAlso ultComa >= 0 Then
                If ultPunto > ultComa Then
                    limpio = limpio.Replace(",", String.Empty)
                Else
                    limpio = limpio.Replace(".", String.Empty).Replace(","c, "."c)
                End If
            ElseIf ultComa >= 0 Then
                Dim cantComas As Integer = limpio.Count(Function(ch) ch = ","c)
                If cantComas > 1 OrElse decimalesPermitidos <= 0 Then
                    limpio = limpio.Replace(",", String.Empty)
                Else
                    limpio = limpio.Replace(","c, "."c)
                End If
            End If

            Dim valor As Decimal
            If Decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, valor) AndAlso valor > 0D Then
                Return valor
            End If
            Return 0D
        End Function

#End Region

    End Class

End Namespace