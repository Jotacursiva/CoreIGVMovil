

Imports System.Collections.ObjectModel
Imports System.Diagnostics.SymbolStore
Imports System.Threading
Imports System.Windows.Input
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports CoreIGVMovil.Core
Imports Microsoft.Extensions.Primitives
Imports Microsoft.Maui.Controls
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports Microsoft.Maui.ApplicationModel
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
        Private _mostrarFotoGrande As Boolean = False
        Public Property MostrarFotoGrande As Boolean
            Get
                Return _mostrarFotoGrande
            End Get
            Set(value As Boolean)
                SetProperty(_mostrarFotoGrande, value, NameOf(MostrarFotoGrande))
            End Set
        End Property

        Private _productoFotoGrande As ListaProducto
        Public Property ProductoFotoGrande As ListaProducto
            Get
                Return _productoFotoGrande
            End Get
            Set(value As ListaProducto)
                SetProperty(_productoFotoGrande, value, NameOf(ProductoFotoGrande))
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
        Public ReadOnly Property ComandoOpcionesFoto As Command(Of ListaProducto)
        Public ReadOnly Property ComandoCerrarFotoGrande As RelayCommand

#End Region






#Region "El Public Sub New"

        Private ReadOnly _lectorQr As IInvocadorLectorQr
        Private ReadOnly _servicio As IConsultorDeProductosServicio
        Private ReadOnly _dialog As IdialogService
        Private Shared ReadOnly separator As Char() = {"("c, ")"c}
        Private ReadOnly _invocadorConsultorProductosMostrarExistenciaPopUp As IInvocadorConsultorProductosMostrarExistenciaPopUp
        Private ReadOnly _invocadorConsultorProductosMostrarUbicacionPopUp As IInvocadorConsultorProductosMostrarUbicacionPopUp
        Private ReadOnly _mensajeria As IMessenger
        Private ReadOnly _selectorImagen As ISelectorImagenProducto
        Private _ctsImagenes As CancellationTokenSource
        Public Sub New(LectorQr As IInvocadorLectorQr,
                       Servicio As IConsultorDeProductosServicio,
                       Dialog As IdialogService,
                       IInvocadorConsultorProductosMostrarExistenciaPopUp As IInvocadorConsultorProductosMostrarExistenciaPopUp,
                       IInvocadorConsultorProductosMostrarUbicacionPopUp As IInvocadorConsultorProductosMostrarUbicacionPopUp,
                       Mensajeria As IMessenger,
                       SelectorImagen As ISelectorImagenProducto)
            _lectorQr = LectorQr
            _servicio = Servicio
            _dialog = Dialog
            _mensajeria = Mensajeria
            _selectorImagen = SelectorImagen
            _invocadorConsultorProductosMostrarExistenciaPopUp = IInvocadorConsultorProductosMostrarExistenciaPopUp
            _invocadorConsultorProductosMostrarUbicacionPopUp = IInvocadorConsultorProductosMostrarUbicacionPopUp
            ListaProductos = New ObservableCollection(Of ListaProducto)
            ListaDepositosModal = New ObservableCollection(Of DetalleDeposito)()
            ProductoSeleccionado = New ListaProducto()
            DepositoSeleccionado = New DetalleDeposito()


            ComandoBuscarProducto = New RelayCommand(AddressOf ComandoEjecutarBuscarProducto)
            ComandoLimpiarLista = New RelayCommand(AddressOf EjecutarLimpiarLista)
            ComandoInvocarEscaner = New RelayCommand(AddressOf EjecutarEscanerQr)

            ComandoVerExistencias = New Command(Of ListaProducto)(AddressOf EjecutarOrquestadorAbrirVentanaExistencia)
            ComandoVerUbicaciones = New Command(Of ListaProducto)(AddressOf EjecutarOrquestadorAbrirVentanaUbicacion)
            ComandoCerrarModales = New RelayCommand(AddressOf EjecutarCerrarModales)
            ComandoEscanearUbicacionModal = New RelayCommand(AddressOf EjecutarOrquetadorCambiarActualizarUbicacion)
            ComandoOpcionesFoto = New Command(Of ListaProducto)(AddressOf EjecutarMenuOpcionesFoto)
            ComandoCerrarFotoGrande = New RelayCommand(AddressOf EjecutarCerrarFotoGrande)
            Busy = False

        End Sub



#End Region


#Region "Orquestadores"

        Private Async Sub ComandoEjecutarBuscarProducto()
            Await OrquestadorBuscarProducto()
        End Sub

        Private Async Function OrquestadorBuscarProducto() As Task

            Await EjecutarOrquestador(Async Function(Token)
                                          'En esta parte mandamos el mensaje para desenfocar
                                          _mensajeria.Enviar(New ConsultorDeProductosMensajeriaDesenfocar(Enfocar.TbCodigo))
                                          If Not Await ProcesoBuscarProducto(Token) Then
                                              'Si no se encontro, recuperamos el foco
                                              _mensajeria.Enviar(New ConsultorDeProductosMensajeriaEnfocar(Enfocar.TbCodigo))
                                          End If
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



        Private Async Sub EjecutarOrquestadorAbrirVentanaExistencia(Producto As ListaProducto)
            Await OrquestadorAbrirVentanaExistencia(Producto)
        End Sub
        Private Async Function OrquestadorAbrirVentanaExistencia(producto As ListaProducto) As Task
            Await EjecutarOrquestador(Async Function()
                                          Await EjecutarAbrirModalExistencias(producto)
                                      End Function,
Sub(Mensaje, Titulo) _dialog.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo))
        End Function


        Private Async Sub EjecutarOrquestadorAbrirVentanaUbicacion(Producto As ListaProducto)
            Await OrquestadorAbrirVentanaUbicacion(Producto)
        End Sub
        Private Async Function OrquestadorAbrirVentanaUbicacion(Producto As ListaProducto) As Task
            Await EjecutarOrquetadorPopUp(
                Function() CargarDepositosEnMemoria(Producto),
Async Function()
    Await _invocadorConsultorProductosMostrarUbicacionPopUp.MostrarUbicacionPopUp(Me)
End Function,
Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo))


        End Function


#End Region



#Region "Codigo y funciones"
        Private Sub AbrirVistaFotoGrande(Producto As ListaProducto)
            If Producto Is Nothing OrElse Not Producto.TieneFoto Then Return

            ProductoFotoGrande = Producto
            MostrarFotoGrande = True
        End Sub

        Private Sub EjecutarCerrarFotoGrande()
            MostrarFotoGrande = False
            ProductoFotoGrande = Nothing
        End Sub

        Private Sub EjecutarLimpiarLista()
            CancelarDescargaImagenes()
            EjecutarCerrarFotoGrande()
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

        Private Async Function EjecutarAbrirModalExistencias(producto As ListaProducto) As Task
            If CargarDepositosEnMemoria(producto) Then
                Await _invocadorConsultorProductosMostrarExistenciaPopUp.MostrarExisteciaPopUp(Me)
            End If
        End Function



        Private Sub EjecutarCerrarModales()
            MostrarExistencia = False
            MostrarUbicacion = False
        End Sub

        Private Async Function EjecutarEscanearUbicacionDesdeModal(Cts As CancellationToken) As Task
            If ProductoSeleccionado Is Nothing Then Return

            'Cerramos el PopUp para liberar de la pantalla
            Await _invocadorConsultorProductosMostrarUbicacionPopUp.CerrarPopUp()
            Await Task.Delay(300)


            'Invocamos el escaner para saber el codigo escaneado
            Dim CodigoEscaneado = Await EscanearUbicacion()
            If String.IsNullOrEmpty(CodigoEscaneado) Then Return

            'En esta parte empaquetamos los datos para llevarlo a la base de datos

            Dim Datos = EmpaquetarDatosUbicacion(CodigoEscaneado)
            If Datos Is Nothing Then Return

            'En esta parte llamamos al servicio de actualizacion

            Dim ResultadoActualizacion = Await ServicioActualizarInsertarUbicacion(Datos, Cts)
            If Not ResultadoActualizacion.Exitoso Then
                If Not String.IsNullOrWhiteSpace(ResultadoActualizacion.MensajeError) AndAlso
                   ResultadoActualizacion.MensajeError.Contains("No se encontró el producto", StringComparison.OrdinalIgnoreCase) Then
                    EliminarProductoDeListaLocal(ProductoSeleccionado.Codigo)
                End If
                Return
            End If
            'ahora actualizamos la interfaz
            Await ActualizarVisualubicacion(Datos)

            'volvemos a mostrar la ventana

            Await _invocadorConsultorProductosMostrarUbicacionPopUp.MostrarUbicacionPopUp(Me)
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




        Private Async Function ProcesoBuscarProducto(Cts As CancellationToken) As Task(Of Boolean)
            ' En esta parte empaquetamos los productos
            Dim Datos = EmpaquetarDatosBusquedaProducto()

            ' En esta parte buscamos los productos en la base de datos
            Dim ResultadoBusqueda = Await BusquedaProducto(Datos, Cts)

            If Not ResultadoBusqueda.Exitoso Then
                CancelarDescargaImagenes()
                EjecutarCerrarFotoGrande()

                ' Si SQL Server confirmó que el código ya no existe, eliminamos su foto en caché
                ' (no la borramos si el fallo fue una desconexión temporal de red)
                If Not String.IsNullOrWhiteSpace(ResultadoBusqueda.MensajeError) AndAlso
                   ResultadoBusqueda.MensajeError.Contains("no encontrado", StringComparison.OrdinalIgnoreCase) Then
                    _selectorImagen.LimpiarCacheProducto(Datos.TextoBusqueda)
                End If

                MainThread.BeginInvokeOnMainThread(Sub()
                                                       ListaProductos.Clear()
                                                   End Sub)
                Return False
            End If

            ' Si fue exitoso, llenamos la lista
            LlenarListaProductos(ResultadoBusqueda.Datos)
            Return True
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
            CancelarDescargaImagenes()
            ListaProductos.Clear()

            If Resultado IsNot Nothing Then
                For Each D In Resultado
                    Dim rutaLocal As String = String.Empty

                    If D.VersionFoto > 0 Then
                        ' Si esta versión exacta ya está reducida en el teléfono, la recuperamos en 0 ms
                        rutaLocal = _selectorImagen.ObtenerRutaCacheSiExiste(D.Codigo, D.VersionFoto)
                    Else
                        ' Si el producto no tiene foto en SQL (o fue eliminada), limpiamos cualquier rastro viejo
                        _selectorImagen.LimpiarCacheProducto(D.Codigo)
                    End If

                    Dim Lista As New ListaProducto With {
                        .Codigo = D.Codigo,
                        .Producto = D.Producto,
                        .Marca = D.Marca,
                        .Modelo = D.Modelo,
                        .ExistenciaTotal = D.ExistenciaTotal,
                        .DetalleDepositos = D.DetalleDepositos,
                        .VersionFoto = D.VersionFoto,
                        .RutaFotoLocal = rutaLocal
                    }
                    ListaProductos.Add(Lista)
                Next

                ' Iniciamos la descarga y compresión en segundo plano para las fotos que faltan en caché
                IniciarCargaDiferidaImagenes()
            End If
        End Sub

        ' =========================================================================
        ' DESCARGA Y REDUCCIÓN DE MINIATURAS EN SEGUNDO PLANO
        ' =========================================================================
        Private Sub IniciarCargaDiferidaImagenes()
            CancelarDescargaImagenes()

            _ctsImagenes = New CancellationTokenSource()
            Dim token = _ctsImagenes.Token

            ' Filtramos solo los productos que tienen foto en SQL y aún no están en la caché local
            Dim pendientes = ListaProductos.Where(Function(p) p.TieneFotoEnBd AndAlso p.FaltaFoto).ToList()
            If pendientes.Count = 0 Then Return

            Task.Run(Async Function()
                         Using semaforoDescarga As New SemaphoreSlim(3, 3)
                             Dim tareas As New List(Of Task)()

                             For Each prod In pendientes
                                 If token.IsCancellationRequested Then Exit For

                                 Await semaforoDescarga.WaitAsync(token)

                                 Dim tarea = Task.Run(Async Function()
                                                          Try
                                                              If token.IsCancellationRequested Then Return

                                                              ' 1. Descargamos los bytes desde SQL (ya normalizados de UTF-16LE a JPEG puro)
                                                              Dim respuestaFoto = Await _servicio.ServicioObtenerFotoProducto(prod.Codigo, token)

                                                              If respuestaFoto.Exitoso AndAlso respuestaFoto.Datos IsNot Nothing AndAlso respuestaFoto.Datos.Length > 0 Then
                                                                  ' 2. Reducimos a 200x200 px (~8 KB) en el teléfono y liberamos el Byte()
                                                                  Dim nuevaRuta = Await _selectorImagen.GuardarMiniaturaDesdeSqlAsync(prod.Codigo, prod.VersionFoto, respuestaFoto.Datos)

                                                                  ' 3. Actualizamos la tarjeta en el hilo visual
                                                                  If Not String.IsNullOrEmpty(nuevaRuta) AndAlso Not token.IsCancellationRequested Then
                                                                      MainThread.BeginInvokeOnMainThread(Sub()
                                                                                                             prod.RutaFotoLocal = nuevaRuta
                                                                                                         End Sub)
                                                                  End If
                                                              End If
                                                          Catch
                                                              ' Si falla la descarga de una foto puntual, la tarjeta conserva "Sin foto" sin interrumpir las demás
                                                          Finally
                                                              semaforoDescarga.Release()
                                                          End Try
                                                      End Function, token)

                                 tareas.Add(tarea)
                             Next

                             Await Task.WhenAll(tareas)
                         End Using
                     End Function, token)
        End Sub

        Private Sub CancelarDescargaImagenes()
            If _ctsImagenes IsNot Nothing Then
                _ctsImagenes.Cancel()
                _ctsImagenes.Dispose()
                _ctsImagenes = Nothing
            End If
        End Sub

        ' =========================================================================
        ' MENÚ DE OPCIONES Y SUBIDA DE FOTO DESDE GALERÍA HACIA SQL
        ' =========================================================================
        Private Async Sub EjecutarMenuOpcionesFoto(Producto As ListaProducto)
            If Producto Is Nothing Then Return

            Dim opcionElegida As String

            If Producto.TieneFoto Then
                opcionElegida = Await _dialog.MostrarOpciones(
                    $"Foto • Cód. {Producto.Codigo}",
                    "Cancelar",
                    "Ver foto",
                    "Agregar foto"
                )
            Else
                opcionElegida = Await _dialog.MostrarOpciones(
                    $"Foto • Cód. {Producto.Codigo}",
                    "Cancelar",
                    "Agregar foto"
                )
            End If

            Select Case opcionElegida
                Case "Ver foto"
                    AbrirVistaFotoGrande(Producto)
                Case "Agregar foto"
                    Await ProcesarAgregarFotoGaleria(Producto)
            End Select
        End Sub
        Private Async Function ProcesarAgregarFotoGaleria(Producto As ListaProducto) As Task
            Try
                ' 1. Abrimos la galería y comprimimos la imagen seleccionada (sin bloquear la UI con Busy)
                Dim resultado = Await _selectorImagen.SeleccionarGaleria(Producto.Codigo)

                ' Si el usuario cerró la galería sin elegir nada, salimos sin hacer nada
                If resultado Is Nothing OrElse resultado.ByteSql Is Nothing Then Return

                ' 2. Entramos al Orquestador protegido por semáforo y Busy = True para guardar en SQL Server
                Await EjecutarOrquestador(
                    Async Function(Token)
                        Dim datosEnvio As New DatosGuardarFotoProducto With {
                            .CodigoProducto = Producto.Codigo,
                            .FotoBytes = resultado.ByteSql
                        }

                        Dim respuestaSql = Await _servicio.ServicioActualizarFotoProducto(datosEnvio, Token)

                        If respuestaSql.Exitoso Then
                            ' Actualizamos la tarjeta en pantalla inmediatamente
                            MainThread.BeginInvokeOnMainThread(Sub()
                                                                   Producto.RefrescarFotoLocal(resultado.RutaLocal)
                                                               End Sub)

                            Await _dialog.MostrarInformacionAsync("Fotografía guardada correctamente en la base de datos.", "Foto Registrada")
                        Else
                            ' Si el código fue eliminado en SQL Server, retiramos la tarjeta y borramos su caché local
                            If Not String.IsNullOrWhiteSpace(respuestaSql.MensajeError) AndAlso
                               respuestaSql.MensajeError.Contains("No se encontró el producto", StringComparison.OrdinalIgnoreCase) Then
                                EliminarProductoDeListaLocal(Producto.Codigo)
                            End If

                            Await _dialog.MostrarErrorAsync(respuestaSql.MensajeError, "Error al guardar")
                        End If
                    End Function,
                    Sub(Mensaje, Titulo) _dialog.MostrarInformacionAsync(Mensaje, Titulo),
                    Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo)
                )

            Catch exPermiso As PermissionException
                _dialog.MostrarErrorAsync(exPermiso.Message, "Permiso Requerido")

            Catch ex As Exception
                _dialog.MostrarErrorAsync(ex.Message, "Error al procesar la imagen")
            End Try
        End Function

        Private Sub EliminarProductoDeListaLocal(Codigo As String)
            If String.IsNullOrWhiteSpace(Codigo) Then Return

            Dim codigoNormalizado As String = Codigo.Trim()

            ' 1. Borramos cualquier fotografía guardada en la caché del teléfono para este código
            _selectorImagen.LimpiarCacheProducto(codigoNormalizado)

            ' 2. Si el visor en pantalla grande estaba mostrando este producto, lo cerramos
            If ProductoFotoGrande IsNot Nothing AndAlso
               String.Equals(ProductoFotoGrande.Codigo?.Trim(), codigoNormalizado, StringComparison.OrdinalIgnoreCase) Then
                EjecutarCerrarFotoGrande()
            End If

            ' 3. Retiramos la tarjeta de la lista visible en pantalla
            MainThread.BeginInvokeOnMainThread(Sub()
                                                   Dim productoEnLista = ListaProductos.FirstOrDefault(
                                                       Function(p) String.Equals(p.Codigo?.Trim(), codigoNormalizado, StringComparison.OrdinalIgnoreCase))

                                                   If productoEnLista IsNot Nothing Then
                                                       ListaProductos.Remove(productoEnLista)
                                                   End If
                                               End Sub)
        End Sub



#End Region













    End Class


End Namespace

