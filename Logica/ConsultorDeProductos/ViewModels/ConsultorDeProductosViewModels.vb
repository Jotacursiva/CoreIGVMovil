

Imports System.Collections.ObjectModel
Imports System.Threading
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core
Imports Microsoft.Extensions.Primitives
Imports Microsoft.Maui.Controls
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Namespace Logica

    Public Class ConsultorDeProductosViewModels
        Inherits VMBASE

#Region "Los Bindings"
        ''' <summary>
        ''' La lista a utilizar en la aplicacion que contiene los productos
        ''' </summary>
        Private _listaProductos As ObservableCollection(Of ListaProducto)
        Public Property ListaProductos As ObservableCollection(Of ListaProducto)
            Get
                Return _listaProductos
            End Get
            Set(value As ObservableCollection(Of ListaProducto))
                SetProperty(_listaProductos, value, NameOf(ListaProductos))
            End Set
        End Property
        ''' <summary>
        ''' Sirve para tener la memoria del producto a buscar.
        ''' </summary>
        Private _codigoProducto As String
        Public Property CodigoProducto As String
            Get
                Return _codigoProducto
            End Get
            Set(value As String)
                SetProperty(_codigoProducto, value, NameOf(CodigoProducto))
            End Set
        End Property
        Private _tecladoNumerico As Boolean = False
        Public Property TecladoNumerico As Boolean
            Get
                Return _tecladoNumerico
            End Get
            Set(value As Boolean)
                SetProperty(_tecladoNumerico, value, NameOf(TecladoNumerico))
            End Set
        End Property
        Private _mostrarUbicacion As Boolean = False
        Public Property MostrarUbicacion As Boolean
            Get
                Return _mostrarUbicacion
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarUbicacion, value, NameOf(MostrarUbicacion))
            End Set
        End Property
        Private _mostrarExistencia As Boolean = False
        Public Property MostrarExistencia As Boolean
            Get
                Return _mostrarExistencia
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarExistencia, value, NameOf(MostrarExistencia))
            End Set
        End Property
        Private _productoSeleccionado As ListaProducto
        Public Property ProductoSeleccionado As ListaProducto
            Get
                Return _productoSeleccionado
            End Get
            Set(value As ListaProducto)
                SetProperty(_productoSeleccionado, value, NameOf(ProductoSeleccionado))
            End Set
        End Property
        Private _listaDepositosModal As ObservableCollection(Of DetalleDeposito)
        Public Property ListaDepositosModal As ObservableCollection(Of DetalleDeposito)
            Get
                Return _listaDepositosModal
            End Get
            Set(value As ObservableCollection(Of DetalleDeposito))
                SetProperty(_listaDepositosModal, value, NameOf(ListaDepositosModal))
            End Set
        End Property

        Private _depositoSeleccionado As DetalleDeposito
        Public Property DepositoSeleccionado As DetalleDeposito
            Get
                Return _depositoSeleccionado
            End Get
            Set(value As DetalleDeposito)
                SetProperty(_depositoSeleccionado, value, NameOf(DepositoSeleccionado))
            End Set
        End Property

#End Region


#Region "Los comandos"

        Public ReadOnly Property ComandoBuscarProducto As RelayCommand
        Public ReadOnly Property ComandoLimpiarLista As RelayCommand
        Public ReadOnly Property ComandoInvocarEscaner As RelayCommand
        Public ReadOnly Property ComandoRegresar As RelayCommand
        Public ReadOnly Property ComandoVerInformacion As Command(Of ListaProducto)
        Public ReadOnly Property ComandoVerExistencias As Command(Of ListaProducto)
        Public ReadOnly Property ComandoVerUbicaciones As Command(Of ListaProducto)
        Public ReadOnly Property ComandoCerrarModales As RelayCommand
        Public ReadOnly Property ComandoEscanearUbicacionModal As RelayCommand

#End Region






#Region "El Public Sub New"

        Private ReadOnly _lectorQr As IInvocadorLectorQr
        Private ReadOnly _servicio As IConsultorDeProductosServicio
        Private ReadOnly _dialog As IdialogService
        Private Shared ReadOnly separator As Char() = {"("c, ")"c}
        Public Sub New(LectorQr As IInvocadorLectorQr,
                       Servicio As IConsultorDeProductosServicio,
                       Dialog As IdialogService)
            _lectorQr = LectorQr
            _servicio = Servicio
            _dialog = Dialog
            ListaProductos = New ObservableCollection(Of ListaProducto)
            ListaDepositosModal = New ObservableCollection(Of DetalleDeposito)()
            ProductoSeleccionado = New ListaProducto()
            DepositoSeleccionado = New DetalleDeposito()


            ComandoBuscarProducto = New RelayCommand(AddressOf ComandoEjecutarBuscarProducto)
            ComandoLimpiarLista = New RelayCommand(AddressOf EjecutarLimpiarLista)
            ComandoInvocarEscaner = New RelayCommand(AddressOf EjecutarEscanerQr)

            ComandoVerExistencias = New Command(Of ListaProducto)(AddressOf EjecutarAbrirModalExistencias)
            ComandoVerUbicaciones = New Command(Of ListaProducto)(AddressOf EjecutarAbrirModalUbicaciones)
            ComandoCerrarModales = New RelayCommand(AddressOf EjecutarCerrarModales)
            ComandoEscanearUbicacionModal = New RelayCommand(AddressOf EjecutarOrquetadorCambiarActualizarUbicacion)
            Busy = False

        End Sub



#End Region


#Region "Orquestadores"

        Private Async Sub ComandoEjecutarBuscarProducto()
            Await OrquestadorBuscarProducto()
        End Sub

        Private Async Function OrquestadorBuscarProducto() As Task

            Await EjecutarOrquestador(Async Function(Token)
                                          Await ProcesoBuscarProducto(Token)

                                      End Function,
Sub(Mensaje, Titulo) _dialog.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo))



        End Function

        Private Async Sub EjecutarOrquetadorCambiarActualizarUbicacion()
            Await OrquestadorCambiarActualizarUbicacion()
        End Sub

        Private Async Function OrquestadorCambiarActualizarUbicacion() As Task
            Await EjecutarOrquestador(Async Function(Token)
                                          Await EjecutarEscanearUbicacionDesdeModal(Token)
                                      End Function,
Sub(Mensaje, Titulo) _dialog.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo))
        End Function


#End Region



#Region "Codigo y funciones"

        Private Sub EjecutarLimpiarLista()
            ListaProductos.Clear()
            CodigoProducto = String.Empty
        End Sub

        Private Async Sub EjecutarEscanerQr()
            Dim codigoEscaneado = Await _lectorQr.MostrarVentanaEscaner(FiltroEscaneo.ReglaDigitos)
            If Not String.IsNullOrWhiteSpace(codigoEscaneado) Then
                CodigoProducto = codigoEscaneado.Trim()
                Await OrquestadorBuscarProducto()
            End If
        End Sub



        Private Function CargarDepositosEnMemoria(producto As ListaProducto) As Boolean
            If producto Is Nothing OrElse String.IsNullOrWhiteSpace(producto.DetalleDepositos) Then Return False

            Try
                ProductoSeleccionado = producto
                Dim depositos = JsonConvert.DeserializeObject(Of List(Of DetalleDeposito))(producto.DetalleDepositos)

                ListaDepositosModal.Clear()
                If depositos IsNot Nothing Then
                    For Each d In depositos
                        ListaDepositosModal.Add(d)
                    Next
                End If
                DepositoSeleccionado = ListaDepositosModal.FirstOrDefault()
                Return True
            Catch ex As Exception
                _dialog.MostrarErrorAsync(ex.Message, "Error")
                Return False
            End Try
        End Function

        Private Sub EjecutarAbrirModalExistencias(producto As ListaProducto)
            If CargarDepositosEnMemoria(producto) Then
                MostrarUbicacion = False
                MostrarExistencia = True
            End If
        End Sub

        Private Sub EjecutarAbrirModalUbicaciones(producto As ListaProducto)
            If CargarDepositosEnMemoria(producto) Then
                MostrarExistencia = False
                MostrarUbicacion = True
            End If
        End Sub

        Private Sub EjecutarCerrarModales()
            MostrarExistencia = False
            MostrarUbicacion = False
        End Sub

        Private Async Function EjecutarEscanearUbicacionDesdeModal(Cts As CancellationToken) As Task
            If ProductoSeleccionado Is Nothing Then Return

            'Invocamos el escaner para saber el codigo escaneado
            Dim CodigoEscaneado = Await EscanearUbicacion()
            If String.IsNullOrEmpty(CodigoEscaneado) Then Return

            'En esta parte empaquetamos los datos para llevarlo a la base de datos

            Dim Datos = EmpaquetarDatosUbicacion(CodigoEscaneado)
            If Datos Is Nothing Then Return

            'En esta parte llamamos al servicio de actualizacion

            Dim ResultadoActualizacion = Await ServicioActualizarInsertarUbicacion(Datos, Cts)
            If Not ResultadoActualizacion.Exitoso Then Return
            'ahora actualizamos la interfaz
            Await ActualizarVisualubicacion(Datos)

        End Function

        Private Async Function ActualizarVisualubicacion(Datos As DatosActualizarUbicacion) As Task(Of Boolean)
            'En esta parte actualizamos en tiempo real la ubicacion
            Dim UbicacionActualizada = ListaDepositosModal.FirstOrDefault(Function(x) x.Deposito = Datos.CodigoDeposito)

            If UbicacionActualizada Is Nothing Then
                Return False
            Else
                'Actualizamos el texto
                UbicacionActualizada.Ubicacion = Datos.Ubicacion
                'Actualizamos el Json
                ProductoSeleccionado.DetalleDepositos = JsonConvert.SerializeObject(ListaDepositosModal)
                'Notificamos
                Await _dialog.MostrarInformacionAsync("Ubicación actualizada con éxito", "Mensaje")
                Return True
            End If

        End Function


        Private Async Function EscanearUbicacion() As Task(Of String)
            'En esta parte escaneamos la ubicacion para poder guardarlos en la base de datos
            Dim NuevaUbicacion = Await _lectorQr.MostrarVentanaEscaner(FiltroEscaneo.ReglaUbicacionQr)
            'si no lee nada, retornamos
            If String.IsNullOrEmpty(NuevaUbicacion) Then
                Return String.Empty
            Else
                Return NuevaUbicacion
            End If
        End Function

        Private Function EmpaquetarDatosUbicacion(NuevaUbicacion As String) As DatosActualizarUbicacion
            'En esta parte retornamos las partes del CodigoQr
            Dim Partes As String() = NuevaUbicacion.Split(separator, StringSplitOptions.RemoveEmptyEntries)
            If Partes.Length = 3 Then
                Dim Datos As New DatosActualizarUbicacion With {.CodigoDeposito = Partes(1), .Ubicacion = Partes(2), .CodigoProducto = ProductoSeleccionado.Codigo}
                Return Datos
            Else
                Return Nothing
            End If
        End Function

        Private Async Function ServicioActualizarInsertarUbicacion(Datos As DatosActualizarUbicacion,
                                                                   Cts As CancellationToken) As Task(Of ResultadoSql)

            'Aqui llamamos al servicio
            Dim Resultado = Await _servicio.ServicioInsertarActualizarUbicacion(Datos, Cts)
            If Not Resultado.Exitoso Then
                Await _dialog.MostrarErrorAsync(Resultado.MensajeError, "Error")
            End If
            Return Resultado
        End Function




        Private Async Function ProcesoBuscarProducto(Cts As CancellationToken) As Task

            'En esta parte empaquetamos los productos
            Dim Datos = EmpaquetarDatosBusquedaProducto()
            'En esta parte buscamos los productos en la base de datos
            Dim ResultadoBusqueda = Await BusquedaProducto(Datos, Cts)
            If Not ResultadoBusqueda.Exitoso Then Return
            'Si fue exitoso, llemanos la lista
            LlenarListaProductos(ResultadoBusqueda.Datos)

        End Function



        Private Function EmpaquetarDatosBusquedaProducto() As DatosBusquedaProducto
            'si es digito y es menor a 6, entonces completamos con los ceros automaticamente, en caso contrario, no hace nada
            CodigoProducto = CodigoProducto.CompletarCeros(6)
            Dim Datos As New DatosBusquedaProducto With {.TextoBusqueda = CodigoProducto}
            Return Datos

        End Function


        Private Async Function BusquedaProducto(Datos As DatosBusquedaProducto,
                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)))
            'Buscamos los productos y retornamos
            Dim ResultadoBusqueda = Await _servicio.ServicioConsultaBuscarCodigo(Datos, Cts)
            'Si da error, se notifica
            If Not ResultadoBusqueda.Exitoso Then
                Await _dialog.MostrarErrorAsync(ResultadoBusqueda.MensajeError, "Error de busqueda")
            End If
            Return ResultadoBusqueda

        End Function

        Private Sub LlenarListaProductos(Resultado As IEnumerable(Of ResultadoBusquedaProducto))

            ListaProductos.Clear()
            If Resultado IsNot Nothing Then
                For Each D In Resultado
                    Dim Lista As New ListaProducto With {.Codigo = D.Codigo,
                        .Producto = D.Producto,
                        .Marca = D.Marca,
                        .Modelo = D.Modelo,
                        .ExistenciaTotal = D.ExistenciaTotal,
                        .DetalleDepositos = D.DetalleDepositos}
                    ListaProductos.Add(Lista)
                Next
            End If


        End Sub



#End Region













    End Class


End Namespace

