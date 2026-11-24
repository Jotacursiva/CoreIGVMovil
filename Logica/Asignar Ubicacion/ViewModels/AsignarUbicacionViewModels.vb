Imports System.Collections.ObjectModel
Imports System.Globalization
Imports System.Text.RegularExpressions
Imports System.Threading
Imports CoreIGVMovil.AsignarUbicacionModels
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.Core.RelayCommand
Imports Microsoft.Maui.ApplicationModel
Imports Microsoft.Maui.Controls

Namespace Logica

    Public Class AsignarUbicacionViewModels
        Inherits VMBASE

#Region "Propiedades Enlazadas"

        Private _listaDatosProducto As ObservableCollection(Of ListaProducto)
        Public Property ListaDatosProducto As ObservableCollection(Of ListaProducto)
            Get
                Return _listaDatosProducto
            End Get
            Set(value As ObservableCollection(Of ListaProducto))
                SetProperty(_listaDatosProducto, value, NameOf(ListaDatosProducto))
                ComandoGuardarUbicacion?.NotificarCambios()
            End Set
        End Property

        Private _codigoDeposito As String
        Public Property CodigoDeposito As String
            Get
                Return _codigoDeposito
            End Get
            Set(value As String)
                SetProperty(_codigoDeposito, value, NameOf(CodigoDeposito))
                ComandoBuscarDepsosito?.NotificarCambios()
            End Set
        End Property

        Private _descripcionDeposito As String = String.Empty
        Public Property DescripcionDeposito As String
            Get
                Return _descripcionDeposito
            End Get
            Set(value As String)
                SetProperty(_descripcionDeposito, value, NameOf(DescripcionDeposito))
            End Set
        End Property

        Private _idInventarioActivo As Integer = 0
        Public Property IdInventarioActivo As Integer
            Get
                Return _idInventarioActivo
            End Get
            Set(value As Integer)
                SetProperty(_idInventarioActivo, value, NameOf(IdInventarioActivo))
                ComandoValidarUbicacion?.NotificarCambios()
                ComandoBuscarCodigo?.NotificarCambios()
            End Set
        End Property

        Private _codigoProducto As String
        Public Property CodigoProducto As String
            Get
                Return _codigoProducto
            End Get
            Set(value As String)
                SetProperty(_codigoProducto, value, NameOf(CodigoProducto))
                ComandoBuscarCodigo?.NotificarCambios()
            End Set
        End Property

        Private _ubicacion As String
        Public Property Ubicacion As String
            Get
                Return _ubicacion
            End Get
            Set(value As String)
                SetProperty(_ubicacion, value, NameOf(Ubicacion))
                ComandoBuscarCodigo?.NotificarCambios()
            End Set
        End Property

        Private _tecladoNumerico As Boolean = True
        Public Property TecladoNumerico As Boolean
            Get
                Return _tecladoNumerico
            End Get
            Set(value As Boolean)
                SetProperty(_tecladoNumerico, value, NameOf(TecladoNumerico))
            End Set
        End Property

        Private _habilitarCodigoDeposito As Boolean = True
        Public Property HabilitarCodigoDeposito As Boolean
            Get
                Return _habilitarCodigoDeposito
            End Get
            Set(value As Boolean)
                SetProperty(_habilitarCodigoDeposito, value, NameOf(HabilitarCodigoDeposito))
                ComandoBuscarDepsosito?.NotificarCambios()
                ComandoInvocarEscaner?.NotificarCambios()
            End Set
        End Property

        Private _habilitarCodigoUbicacion As Boolean = False
        Public Property HabilitarCodigoUbicacion As Boolean
            Get
                Return _habilitarCodigoUbicacion
            End Get
            Set(value As Boolean)
                SetProperty(_habilitarCodigoUbicacion, value, NameOf(HabilitarCodigoUbicacion))
                ComandoInvocarEscaner?.NotificarCambios()
                ComandoValidarUbicacion?.NotificarCambios()
            End Set
        End Property

        Private _habilitarCodigoProducto As Boolean = False
        Public Property HabilitarCodigoProducto As Boolean
            Get
                Return _habilitarCodigoProducto
            End Get
            Set(value As Boolean)
                SetProperty(_habilitarCodigoProducto, value, NameOf(HabilitarCodigoProducto))
                ComandoInvocarEscanerCodigoProducto?.NotificarCambios()
            End Set
        End Property

        Private _mostrarPanelConteo As Boolean = False
        Public Property MostrarPanelConteo As Boolean
            Get
                Return _mostrarPanelConteo
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarPanelConteo, value, NameOf(MostrarPanelConteo))
            End Set
        End Property

        Private _productoEnConteo As ListaProducto
        Public Property ProductoEnConteo As ListaProducto
            Get
                Return _productoEnConteo
            End Get
            Set(value As ListaProducto)
                SetProperty(_productoEnConteo, value, NameOf(ProductoEnConteo))
            End Set
        End Property

#End Region

#Region "Campos y Comandos"

        Private _EstaEscaneando As Boolean = False
        Private Shared ReadOnly separator As Char() = {"("c, ")"c}

        Private ReadOnly _servicio As IAsignarUbicacionServicio
        Private ReadOnly _dilogService As IdialogService
        Private ReadOnly _mensajeria As IMessenger
        Private ReadOnly _lectorQr As IInvocadorLectorQr
        Private ReadOnly _navegacion As IServicioNavegacion

        Public ReadOnly Property ComandoBuscarDepsosito As RelayCommand
        Public ReadOnly Property ComandoBuscarCodigo As RelayCommand
        Public ReadOnly Property ComandoEliminarProducto As RelayCommandConParametro(Of ListaProducto)
        Public ReadOnly Property ComandoResetearValores As RelayCommand
        Public ReadOnly Property ComandoInvocarEscaner As RelayCommand
        Public ReadOnly Property ComandoInvocarEscanerCodigoProducto As RelayCommand
        Public ReadOnly Property ComandoValidarUbicacion As RelayCommand
        Public ReadOnly Property ComandoGuardarUbicacion As RelayCommand
        Public ReadOnly Property ComandoRegresar As RelayCommand

        Public ReadOnly Property ComandoSumarConteoProducto As Command(Of ListaProducto)
        Public ReadOnly Property ComandoRestarConteoProducto As Command(Of ListaProducto)
        Public ReadOnly Property ComandoAbrirConteoProducto As Command(Of ListaProducto)
        Public ReadOnly Property ComandoConfirmarConteo As RelayCommand
        Public ReadOnly Property ComandoSumarRapido As Command(Of String)
        Public ReadOnly Property ComandoIgualarTeorico As RelayCommand

        Private _esProductoNuevoEnPanel As Boolean = False
        Private Const OPCION_SUMAR As String = "➕ Sumar más unidades"
        Private Const OPCION_REEMPLAZAR As String = "✏️ Volver a contar (reemplazar)"
        Private Const OPCION_SUMAR_SQL As String = "➕ Sumar al conteo anterior"
        Private Const OPCION_VALIDAR_SQL As String = "🔄 Contar lo que es (reemplazar anterior)"
        Private Const OPCION_CANCELAR As String = "Cancelar"
        Public ReadOnly Property ComandoCancelarConteo As RelayCommand
#End Region

#Region "Constructor"

        Public Sub New(Servicio As IAsignarUbicacionServicio,
                       DialogService As IdialogService,
                       Mensajeria As IMessenger,
                       LectorQr As IInvocadorLectorQr,
                       Navegacion As IServicioNavegacion)

            _servicio = Servicio
            _dilogService = DialogService
            _mensajeria = Mensajeria
            _lectorQr = LectorQr
            _navegacion = Navegacion

            ListaDatosProducto = New ObservableCollection(Of ListaProducto)()

            ComandoBuscarDepsosito = New RelayCommand(
                AddressOf ComandoOrquestadorBuscarDeposito,
                Function() Not String.IsNullOrWhiteSpace(CodigoDeposito) AndAlso HabilitarCodigoDeposito)

            ComandoValidarUbicacion = New RelayCommand(
                AddressOf EjecutarComandoValidarUbicacion,
                Function() IdInventarioActivo > 0 AndAlso HabilitarCodigoUbicacion)

            ComandoBuscarCodigo = New RelayCommand(
                AddressOf ComandoOrquestadorBuscarCodigo,
                Function() IdInventarioActivo > 0 AndAlso Not String.IsNullOrWhiteSpace(CodigoProducto) AndAlso Not String.IsNullOrWhiteSpace(Ubicacion))

            ComandoEliminarProducto = New RelayCommandConParametro(Of ListaProducto)(AddressOf Eliminarproducto)
            ComandoResetearValores = New RelayCommand(AddressOf EjecutarComandoResetearValores)

            ComandoInvocarEscaner = New RelayCommand(
                AddressOf AbrirEscanerQr,
                Function() HabilitarCodigoDeposito OrElse HabilitarCodigoUbicacion)

            ComandoInvocarEscanerCodigoProducto = New RelayCommand(
                AddressOf EscanerBuscarCodigoProducto,
                Function() HabilitarCodigoProducto)

            ComandoGuardarUbicacion = New RelayCommand(
                AddressOf ComandoOrquestadorInsertarUbicacion,
                Function() ListaDatosProducto IsNot Nothing AndAlso ListaDatosProducto.Any(Function(x) x.CantidadTotalEstaPasada > 0D))

            ComandoRegresar = New RelayCommand(AddressOf IntentarSalir)

            ComandoSumarConteoProducto = New Command(Of ListaProducto)(
                Sub(item)
                    item?.IncrementarUnidad()
                    ComandoGuardarUbicacion?.NotificarCambios()
                End Sub)

            ComandoRestarConteoProducto = New Command(Of ListaProducto)(
                Sub(item)
                    item?.DecrementarUnidad()
                    ComandoGuardarUbicacion?.NotificarCambios()
                End Sub)

            ComandoAbrirConteoProducto = New Command(Of ListaProducto)(AddressOf EjecutarAbrirConteoProducto)
            ComandoConfirmarConteo = New RelayCommand(AddressOf EjecutarConfirmarConteo)
            ComandoSumarRapido = New Command(Of String)(AddressOf EjecutarSumarRapido)
            ComandoIgualarTeorico = New RelayCommand(AddressOf EjecutarIgualarTeorico)
            ComandoCancelarConteo = New RelayCommand(AddressOf EjecutarCancelarConteo)

            AddHandler ListaDatosProducto.CollectionChanged, Sub() ComandoGuardarUbicacion?.NotificarCambios()
        End Sub

#End Region

#Region "Los Comandos"

        Private Async Sub ComandoOrquestadorBuscarDeposito()
            Await OrquestadorBuscarDeposito()
        End Sub

        Private Async Sub ComandoOrquestadorBuscarCodigo()
            Await OrquestadorBuscarCodigo()
        End Sub

        Private Async Sub ComandoOrquestadorInsertarUbicacion()
            Await OrquestadorInsertarUbicacion()
        End Sub

        Private Async Sub IntentarSalir()
            Await EjecutarIntentarSalir()
        End Sub

#End Region

#Region "Los Orquestadores"

        Private Async Function OrquestadorBuscarDeposito() As Task(Of Boolean)
            Dim exitoso As Boolean = False

            Await EjecutarOrquestador(
                Async Function(Token)
                    If Not Await BuscarCodigoDeposito(Token) Then Return
                    HabilitarUbicacion()
                    exitoso = True
                End Function,
                Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))

            Return exitoso
        End Function

        Private Async Function OrquestadorBuscarCodigo() As Task
            Await EjecutarOrquestador(
                Async Function(Token)
                    ValidarCodigoProducto()

                    ' Atajo en memoria (0 ms): si ya está en este estante, reabrimos su conteo sin consultar SQL
                    Dim existenteEnLista = BuscarProductoEnListaActual(CodigoProducto)
                    If existenteEnLista IsNot Nothing Then
                        Await ManejarProductoRepetidoEnEstanteAsync(existenteEnLista)
                        Return
                    End If

                    ' Un solo viaje a SQL: producto + teórico + ya contado + UbicacionActual
                    If Not Await MetodoBuscarCodigoProducto(Token) Then
                        _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                        Return
                    End If
                End Function,
                Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))
        End Function

        Private Async Function OrquestadorInsertarUbicacion() As Task
            ' 1. Consolidamos por seguridad si el panel quedó abierto o con edición en curso
            If ProductoEnConteo IsNot Nothing Then
                ProductoEnConteo.ConsolidarEdicionPanel()
            End If

            ' 2. Candado defensivo de inventario activo
            If IdInventarioActivo <= 0 Then
                Await _dilogService.MostrarErrorAsync(
                    "No hay un inventario activo vinculado a este depósito. Busca nuevamente el depósito antes de guardar.",
                    "Sin Inventario Activo")
                Return
            End If

            ' 3. Limpiamos de la lista cualquier producto que haya quedado en 0 o negativo
            Dim productosEnCero = ListaDatosProducto.Where(Function(x) x.CantidadTotalEstaPasada <= 0D).ToList()

            If productosEnCero.Count > 0 Then
                Await MainThread.InvokeOnMainThreadAsync(
                    Sub()
                        For Each item In productosEnCero
                            ListaDatosProducto.Remove(item)
                        Next
                        ComandoGuardarUbicacion?.NotificarCambios()
                    End Sub)
            End If

            ' 4. Filtramos exclusivamente los productos con cantidad real mayor a cero
            Dim productosValidos = ListaDatosProducto.Where(Function(x) x.CantidadTotalEstaPasada > 0D).ToList()

            If productosValidos.Count = 0 Then
                Await _dilogService.MostrarErrorAsync(
                    "No hay productos con cantidad mayor a cero para guardar. Ingresa al menos una existencia real.",
                    "Sin Cantidades Válidas")
                _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                Return
            End If

            ' 5. Confirmación clara antes de abrir la transacción SQL
            Dim avisoDescartados As String = If(
                productosEnCero.Count > 0,
                $" (se descartaron {productosEnCero.Count} producto(s) con cantidad en 0)",
                String.Empty)

            Dim confirmar As Boolean = Await _dilogService.ConfirmarAsync(
                $"¿Deseas guardar la ubicación '{Ubicacion}' y el conteo de {productosValidos.Count} producto(s) en el Inventario #{IdInventarioActivo}?{avisoDescartados}",
                "Confirmar Guardado")

            If Not confirmar Then Return

            Await EjecutarOrquestador(
                Async Function(Token)
                    Await GuardarUbicacionProducto(productosValidos, Token)
                End Function,
                Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
                Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))
        End Function

#End Region

#Region "Navegación y Control de Estados"

        Public Async Function EjecutarIntentarSalir() As Task
            If Busy Then Return

            If MostrarPanelConteo Then
                EjecutarCancelarConteo()
                Return
            End If

            If ListaDatosProducto IsNot Nothing AndAlso ListaDatosProducto.Any() Then
                Dim confirmar As Boolean = Await _dilogService.ConfirmarAsync(
                    "Aún tienes datos por registrar, ¿deseas salir?",
                    "Confirmación")
                If Not confirmar Then Return
                ResetearValores()
            End If

            Await _navegacion.RegresarAsync()
        End Function

        Private Sub HabilitarUbicacion()
            HabilitarCodigoDeposito = False
            HabilitarCodigoUbicacion = True
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbUbicacion))
        End Sub

        Private Sub HabilitarProducto()
            HabilitarCodigoDeposito = False
            HabilitarCodigoUbicacion = False
            HabilitarCodigoProducto = True
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
        End Sub

        Private Async Sub EjecutarComandoValidarUbicacion()
            If String.IsNullOrWhiteSpace(Ubicacion) Then Return

            Dim ubicacionLimpia As String = Ubicacion.Trim().ToUpperInvariant()
            Dim formatoCorrecto As Boolean = Regex.IsMatch(ubicacionLimpia, "^[A-Z]\d+-[A-Z]\d+-[A-Z]\d+$")

            If formatoCorrecto Then
                Ubicacion = ubicacionLimpia
                HabilitarProducto()
            Else
                Await _dilogService.MostrarErrorAsync(
                    "El código de ubicación debe tener el formato exacto (Ej: P1-E1-A1).",
                    "Formato Inválido")
            End If
        End Sub

        Private Sub ValidarCodigoProducto()
            If Not String.IsNullOrWhiteSpace(CodigoProducto) Then
                Dim codigoLimpio As String = CodigoProducto.Trim()

                If codigoLimpio.Length < 6 AndAlso codigoLimpio.All(AddressOf Char.IsDigit) Then
                    CodigoProducto = codigoLimpio.PadLeft(6, "0"c)
                Else
                    CodigoProducto = codigoLimpio
                End If
            End If
        End Sub

        Private Async Sub EjecutarComandoResetearValores()
            Dim deseaResetear As Boolean = Await _dilogService.ConfirmarAsync(
                "¿Desea reiniciar todo el proceso (incluyendo el depósito)?",
                "Confirmar")
            If deseaResetear Then ResetearValores()
        End Sub

        Private Sub ResetearValores()
            MainThread.BeginInvokeOnMainThread(
                Sub()
                    ListaDatosProducto.Clear()
                    CodigoDeposito = String.Empty
                    CodigoProducto = String.Empty
                    DescripcionDeposito = String.Empty
                    Ubicacion = String.Empty
                    IdInventarioActivo = 0
                    MostrarPanelConteo = False
                    ProductoEnConteo = Nothing
                    HabilitarCodigoDeposito = True
                    HabilitarCodigoUbicacion = False
                    HabilitarCodigoProducto = False

                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbDeposito))
                End Sub)
        End Sub

        Private Sub LimpiarParaSiguienteUbicacion()
            MainThread.BeginInvokeOnMainThread(
                Sub()
                    ListaDatosProducto.Clear()
                    CodigoProducto = String.Empty
                    Ubicacion = String.Empty
                    MostrarPanelConteo = False
                    ProductoEnConteo = Nothing
                    HabilitarCodigoDeposito = False
                    HabilitarCodigoUbicacion = True
                    HabilitarCodigoProducto = False

                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbUbicacion))
                End Sub)
        End Sub

        Private Async Sub Eliminarproducto(ProductoAQuitar As ListaProducto)
            If ProductoAQuitar Is Nothing Then Return

            Dim deseaEliminar As Boolean = Await _dilogService.ConfirmarAsync(
                $"¿Desea quitar el producto {ProductoAQuitar.Producto} de la lista?",
                "Confirmar Eliminación")

            If deseaEliminar Then
                ListaDatosProducto.Remove(ProductoAQuitar)
            End If
        End Sub

#End Region

#Region "BuscarCodigoDeposito"

        Private Async Function BuscarCodigoDeposito(Cts As CancellationToken) As Task(Of Boolean)
            Dim datosDeposito = DatosBuscarCodigoDeposito()
            Dim resultadoServicio = Await BuscarServicioCodigoDeposito(datosDeposito, Cts)

            If Not resultadoServicio.Exitoso Then Return False

            ' Candado: no avanza si el depósito no tiene un inventario ABIERTO
            If resultadoServicio.Datos Is Nothing OrElse resultadoServicio.Datos.IdInventarioActivo <= 0 Then
                IdInventarioActivo = 0
                DescripcionDeposito = String.Empty
                Ubicacion = String.Empty

                Await _dilogService.MostrarErrorAsync(
                    $"El depósito '{resultadoServicio.Datos?.DescripcionDeposito}' ({CodigoDeposito}) no tiene un inventario abierto actualmente. Debe iniciar un inventario activo antes de continuar.",
                    "Sin Inventario Activo")

                _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbDeposito))
                Return False
            End If

            LlenarDatosBuscarCodigoDeposito(resultadoServicio.Datos)
            Return True
        End Function

        Private Async Function BuscarServicioCodigoDeposito(Datos As DatosBuscarDeposito,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito))
            Dim resultadoDeposito = Await _servicio.ServicioBuscarDeposito(Datos, Cts)
            If Not resultadoDeposito.Exitoso Then
                Await _dilogService.MostrarErrorAsync(resultadoDeposito.MensajeError, "Error")
            End If
            Return resultadoDeposito
        End Function

        Private Function DatosBuscarCodigoDeposito() As DatosBuscarDeposito
            Return New DatosBuscarDeposito With {
                .CodigoDeposito = CodigoDeposito?.Trim()
            }
        End Function

        Private Sub LlenarDatosBuscarCodigoDeposito(DatosDeposito As ResultadoBuscarDeposito)
            CodigoDeposito = CodigoDeposito?.Trim()
            DescripcionDeposito = DatosDeposito.DescripcionDeposito
            IdInventarioActivo = DatosDeposito.IdInventarioActivo
        End Sub

#End Region

#Region "MetodoBuscarCodigoProducto y Panel de Conteo"

        Private Function BuscarProductoEnListaActual(codigo As String) As ListaProducto
            If String.IsNullOrWhiteSpace(codigo) Then Return Nothing
            Dim limpio As String = codigo.Trim()
            Return ListaDatosProducto.FirstOrDefault(
                Function(p) String.Equals(p.Codigo?.Trim(), limpio, StringComparison.OrdinalIgnoreCase))
        End Function

        Private Async Function MetodoBuscarCodigoProducto(Cts As CancellationToken) As Task(Of Boolean)
            Dim datos = EmpaquetarBuscarCodigo()
            Dim resultado = Await BuscarServicioCodigoProducto(datos, Cts)
            If Not resultado.Exitoso Then Return False

            ' Si vino por código de barras alterno y su código real ya estaba en la lista, reabrimos su conteo
            Dim existentePorCodigoReal = BuscarProductoEnListaActual(resultado.Datos.Codigo)
            If existentePorCodigoReal IsNot Nothing Then
                existentePorCodigoReal.CantidadTeorica = resultado.Datos.CantidadTeorica
                existentePorCodigoReal.CantidadContada = resultado.Datos.CantidadContada
                Await ManejarProductoRepetidoEnEstanteAsync(existentePorCodigoReal)
                Return True
            End If

            ' Validamos ubicación en memoria con el dato que ya vino en el mismo SELECT
            If Not Await ComprobarUbicacionProducto(resultado.Datos.Codigo, resultado.Datos.UbicacionActual) Then
                CodigoProducto = String.Empty
                Return False
            End If

            Await LlenarListaCodigoProductoAsync(resultado.Datos)
            Return True
        End Function

        Private Async Function BuscarServicioCodigoProducto(Datos As DatosBuscarCodigo,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
            Dim resultadoCodigo = Await _servicio.ServicioBuscarCodigo(Datos, Cts)
            If Not resultadoCodigo.Exitoso Then
                Await _dilogService.MostrarErrorAsync(resultadoCodigo.MensajeError, "Error")
            End If
            Return resultadoCodigo
        End Function

        Private Function EmpaquetarBuscarCodigo() As DatosBuscarCodigo
            Return New DatosBuscarCodigo With {
                .CodigoProducto = CodigoProducto,
                .CodigoDeposito = CodigoDeposito,
                .IdInventario = IdInventarioActivo
            }
        End Function

        Private Async Function ComprobarUbicacionProducto(codigoReal As String,
                                                          ubicacionRegistrada As String) As Task(Of Boolean)
            If String.IsNullOrWhiteSpace(ubicacionRegistrada) Then Return True

            Dim ubicacionGuardada As String = ubicacionRegistrada.Trim()
            Dim ubicacionActual As String = If(Ubicacion, String.Empty).Trim()

            ' Ya pertenece a ESTA misma ubicación -> permitimos continuar para contar su inventario
            If String.Equals(ubicacionGuardada, ubicacionActual, StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If

            ' Estaba registrado en un estante distinto -> pedimos confirmación para reubicar y contar aquí
            Dim deseaContinuar As Boolean = Await _dilogService.ConfirmarAsync(
                $"El código {codigoReal} ya se encuentra registrado en la ubicación {ubicacionGuardada}. ¿Desea actualizarlo a {ubicacionActual} y continuar con el conteo?",
                "Ubicación Diferente")

            Return deseaContinuar
        End Function

        Private Async Function ManejarProductoRepetidoEnEstanteAsync(existente As ListaProducto) As Task
            If existente Is Nothing Then Return

            CodigoProducto = String.Empty

            ' Si ya tiene unidades contadas en este estante, mostramos menú claro de 3 opciones
            If existente.CantidadTotalEstaPasada > 0D Then
                Dim titulo As String = $"{existente.Codigo} ya tiene {existente.CantidadTotalEstaPasada:0.##} en este estante"
                Dim eleccion As String = Await _dilogService.MostrarOpciones(titulo, OPCION_CANCELAR, OPCION_SUMAR, OPCION_REEMPLAZAR)

                ' Si tocó "Cancelar", presionó Atrás o tocó fuera del menú -> NO tocamos nada
                If String.IsNullOrWhiteSpace(eleccion) OrElse eleccion = OPCION_CANCELAR Then
                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                    Return
                End If

                ' Guardamos respaldo ANTES de preparar el modo de edición por si se arrepiente dentro del panel
                existente.GuardarRespaldoEdicion()

                If eleccion = OPCION_SUMAR Then
                    existente.PrepararParaSumarEnEstante()
                ElseIf eleccion = OPCION_REEMPLAZAR Then
                    existente.PrepararParaReemplazarEnEstante()
                Else
                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                    Return
                End If
            Else
                existente.GuardarRespaldoEdicion()
            End If

            ' Recién cuando el usuario confirmó que sí va a editarlo, subimos la tarjeta al índice 0
            Await MainThread.InvokeOnMainThreadAsync(
                Sub()
                    Dim indiceActual As Integer = ListaDatosProducto.IndexOf(existente)
                    If indiceActual > 0 Then
                        ListaDatosProducto.Move(indiceActual, 0)
                    End If
                End Sub)

            AbrirPanelConteo(existente, esNuevo:=False)
        End Function

        Private Async Function LlenarListaCodigoProductoAsync(ResultadoDatos As ResultadoBuscarCodigo) As Task
            If ResultadoDatos Is Nothing Then Return

            Dim codigoLimpio As String = ResultadoDatos.Codigo?.Trim()
            Dim modoSql As ModoConteoInventario = ModoConteoInventario.Sumar

            If ResultadoDatos.CantidadContada > 0D Then
                Dim titulo As String = $"{codigoLimpio} ya tiene {ResultadoDatos.CantidadContada:0.##} contadas en Inv #{IdInventarioActivo}"
                Dim eleccion As String = Await _dilogService.MostrarOpciones(
                    titulo,
                    OPCION_CANCELAR,
                    OPCION_SUMAR_SQL,
                    OPCION_VALIDAR_SQL)

                If String.IsNullOrWhiteSpace(eleccion) OrElse eleccion = OPCION_CANCELAR Then
                    CodigoProducto = String.Empty
                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                    Return
                End If

                If eleccion = OPCION_VALIDAR_SQL Then
                    modoSql = ModoConteoInventario.ReemplazarValidar
                End If
            End If

            Dim yaEstabaAqui As Boolean =
                Not String.IsNullOrWhiteSpace(ResultadoDatos.UbicacionActual) AndAlso
                String.Equals(ResultadoDatos.UbicacionActual.Trim(), If(Ubicacion, String.Empty).Trim(), StringComparison.OrdinalIgnoreCase)

            Dim productoObjetivo As New ListaProducto With {
                .Codigo = codigoLimpio,
                .Producto = ResultadoDatos.Descripcion,
                .Marca = ResultadoDatos.Marca,
                .Modelo = ResultadoDatos.Modelo,
                .CantidadTeorica = ResultadoDatos.CantidadTeorica,
                .CantidadContada = ResultadoDatos.CantidadContada,
                .ModoGuardadoSql = modoSql,
                .YaTieneEstaUbicacion = yaEstabaAqui
            }

            Await MainThread.InvokeOnMainThreadAsync(
                Sub()
                    ListaDatosProducto.Insert(0, productoObjetivo)
                    CodigoProducto = String.Empty
                End Sub)

            ' Guardamos respaldo y marcamos esNuevo:=True para que Cancelar (X) retire el ítem si se arrepiente
            productoObjetivo.GuardarRespaldoEdicion()
            AbrirPanelConteo(productoObjetivo, esNuevo:=True)
        End Function
        Private Sub EjecutarAbrirConteoProducto(producto As ListaProducto)
            If producto Is Nothing Then Return
            producto.GuardarRespaldoEdicion()
            AbrirPanelConteo(producto, esNuevo:=False)
        End Sub
        Private Sub AbrirPanelConteo(producto As ListaProducto, esNuevo As Boolean)
            If producto Is Nothing Then Return
            _esProductoNuevoEnPanel = esNuevo

            MainThread.BeginInvokeOnMainThread(
                Sub()
                    ProductoEnConteo = producto
                    MostrarPanelConteo = True
                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.ConteoProducto))
                End Sub)
        End Sub

        Private Sub EjecutarConfirmarConteo()
            Dim productoActual As ListaProducto = ProductoEnConteo

            If productoActual IsNot Nothing Then
                productoActual.ConsolidarEdicionPanel()

                If productoActual.CantidadTotalEstaPasada <= 0D Then
                    MainThread.BeginInvokeOnMainThread(
                        Sub()
                            If ListaDatosProducto.Contains(productoActual) Then
                                ListaDatosProducto.Remove(productoActual)
                            End If
                            ComandoGuardarUbicacion?.NotificarCambios()
                        End Sub)
                Else
                    ComandoGuardarUbicacion?.NotificarCambios()
                End If
            End If

            _esProductoNuevoEnPanel = False
            MostrarPanelConteo = False
            ProductoEnConteo = Nothing
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
        End Sub
        Private Sub EjecutarCancelarConteo()
            Dim productoActual As ListaProducto = ProductoEnConteo
            Dim eraNuevo As Boolean = _esProductoNuevoEnPanel

            If productoActual IsNot Nothing Then
                If eraNuevo Then
                    ' Si acababa de escanearse y se arrepintió antes de confirmar, lo quitamos de la lista
                    MainThread.BeginInvokeOnMainThread(
                        Sub()
                            If ListaDatosProducto.Contains(productoActual) Then
                                ListaDatosProducto.Remove(productoActual)
                            End If
                            ComandoGuardarUbicacion?.NotificarCambios()
                        End Sub)
                Else
                    ' Si ya existía en el estante, restauramos exactamente lo que tenía antes de abrir el panel
                    productoActual.RestaurarRespaldoEdicion()
                    ComandoGuardarUbicacion?.NotificarCambios()
                End If
            End If

            _esProductoNuevoEnPanel = False
            MostrarPanelConteo = False
            ProductoEnConteo = Nothing
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
        End Sub

        Private Sub EjecutarSumarRapido(montoTexto As String)
            If ProductoEnConteo Is Nothing OrElse String.IsNullOrWhiteSpace(montoTexto) Then Return
            Dim monto As Decimal = 0D
            If Decimal.TryParse(montoTexto, NumberStyles.Number, CultureInfo.InvariantCulture, monto) Then
                ProductoEnConteo.SumarCantidad(monto)
                ComandoGuardarUbicacion?.NotificarCambios()
            End If
        End Sub

        Private Sub EjecutarIgualarTeorico()
            If ProductoEnConteo Is Nothing OrElse Not ProductoEnConteo.PuedeIgualarTeorico Then Return
            ProductoEnConteo.IgualarConTeorico()
            ComandoGuardarUbicacion?.NotificarCambios()
        End Sub

#End Region

#Region "Guardado Transaccional"

        Private Function EmpaquetarDatosInsertarUbicacion(productosValidos As IEnumerable(Of ListaProducto)) As IEnumerable(Of DatosInsertarUbicacionProducto)
            ' Solo enviamos a MA_UBICACIONxPRODUCTO los artículos sin ubicación o que cambiaron de estante
            Return productosValidos _
                .Where(Function(x) Not x.YaTieneEstaUbicacion) _
                .Select(Function(x) New DatosInsertarUbicacionProducto With {
                    .CodigoDeposito = CodigoDeposito,
                    .CodigoProducto = x.Codigo,
                    .Ubicacion = Ubicacion
                }).ToList()
        End Function

        Private Function EmpaquetarDatosInsertarConteo(productosValidos As IEnumerable(Of ListaProducto)) As IEnumerable(Of DatosInsertarConteoInventario)
            Return productosValidos.Select(Function(x) New DatosInsertarConteoInventario With {
                .IdInventario = IdInventarioActivo,
                .CodigoProducto = x.Codigo,
                .CodigoDeposito = CodigoDeposito,
                .Ubicacion = Ubicacion,
                .CantidadContada = x.CantidadTotalEstaPasada,
                .CantidadTeoricaMomento = x.CantidadTeorica,
                .ReemplazarConteoAnterior = (x.ModoGuardadoSql = ModoConteoInventario.ReemplazarValidar)
            }).ToList()
        End Function

        Private Function EmpaquetarGuardarUbicacionInventario(productosValidos As IEnumerable(Of ListaProducto)) As DatosGuardarUbicacionInventario
            Return New DatosGuardarUbicacionInventario With {
                .IdInventario = IdInventarioActivo,
                .CodigoDeposito = CodigoDeposito,
                .DatosUbicacion = EmpaquetarDatosInsertarUbicacion(productosValidos),
                .DatosConteo = EmpaquetarDatosInsertarConteo(productosValidos)
            }
        End Function

        Private Async Function ProcesoActualizarUbicacion(Datos As DatosGuardarUbicacionInventario,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql)
            Dim resultado = Await _servicio.ServicioInsertarUbicacion(Datos, Cts)
            If Not resultado.Exitoso Then
                Await _dilogService.MostrarErrorAsync(resultado.MensajeError, "Error al guardar")
            End If
            Return resultado
        End Function

        Private Async Function GuardarUbicacionProducto(productosValidos As IEnumerable(Of ListaProducto),
                                                        Cts As CancellationToken) As Task
            Dim datos = EmpaquetarGuardarUbicacionInventario(productosValidos)

            Dim resultadoActualizar = Await ProcesoActualizarUbicacion(datos, Cts)
            If Not resultadoActualizar.Exitoso Then Return


            LimpiarParaSiguienteUbicacion()
        End Function

#End Region

#Region "Escáner"

        Private Async Sub AbrirEscanerQr()
            If _EstaEscaneando Then Return
            _EstaEscaneando = True

            Try
                _mensajeria.Enviar(New MensajeriaDesenfocarAsignarUbicacion(Enfocar.TbDeposito))

                Dim codigoLeido As String = Await _lectorQr.MostrarVentanaEscaner(Function(Codigo) Codigo.StartsWith(ReglaQR))
                If String.IsNullOrEmpty(codigoLeido) Then Return

                Dim partes As String() = codigoLeido.Split(separator, StringSplitOptions.RemoveEmptyEntries)

                If partes.Length = 3 Then
                    CodigoDeposito = partes(1).Trim()

                    If Not Await OrquestadorBuscarDeposito() Then Return

                    Ubicacion = partes(2).Trim().ToUpperInvariant()
                    EjecutarComandoValidarUbicacion()
                Else
                    Await _dilogService.MostrarErrorAsync("El formato del QR es incorrecto.", "Error")
                End If
            Catch ex As Exception
                _dilogService.MostrarErrorAsync($"Error al leer el código QR: {ex.Message}", "Error de Escáner")
            Finally
                _EstaEscaneando = False
            End Try
        End Sub

        Private Async Sub EscanerBuscarCodigoProducto()
            If _EstaEscaneando Then Return
            _EstaEscaneando = True

            Try
                _mensajeria.Enviar(New MensajeriaDesenfocarAsignarUbicacion(Enfocar.TbCodigo))

                ' Si también deseas leer códigos de barras comerciales (EAN-13 / UPC),
                ' puedes cambiar la condición a: Not String.IsNullOrWhiteSpace(Codigo) AndAlso Not Codigo.StartsWith(ReglaQR)
                Dim codigoLeido As String = Await _lectorQr.MostrarVentanaEscaner(
                    Function(Codigo) Codigo.Length = 6 AndAlso
                                     Not Codigo.StartsWith(ReglaQR) AndAlso
                                     Codigo.All(AddressOf Char.IsDigit))

                If String.IsNullOrEmpty(codigoLeido) Then Return

                CodigoProducto = codigoLeido
                Await OrquestadorBuscarCodigo()
            Catch ex As Exception
                _dilogService.MostrarErrorAsync($"Error al escanear el producto: {ex.Message}", "Error de Escáner")
            Finally
                _EstaEscaneando = False
            End Try
        End Sub

#End Region

    End Class

End Namespace