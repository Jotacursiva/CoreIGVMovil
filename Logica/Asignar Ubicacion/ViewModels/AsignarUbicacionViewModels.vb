Imports System.Collections.ObjectModel
Imports System.Threading
Imports CoreIGVMovil.Logica
Imports CoreIGVMovil.AsignarUbicacionModels
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.Core.RelayCommand
Imports System.Text.RegularExpressions
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Maui.Devices
Imports Microsoft.Maui.Controls.PlatformConfiguration
Imports Microsoft.Maui.ApplicationModel

Namespace Logica


    Public Class AsignarUbicacionViewModels
        Inherits VMBASE
        Private Const ReglaQR As String = "(IGVQR$#)"


        Private _listaDatosProducto As ObservableCollection(Of ListaProducto)
        Public Property ListaDatosProducto As ObservableCollection(Of ListaProducto)
            Get
                Return _listaDatosProducto
            End Get
            Set(value As ObservableCollection(Of ListaProducto))
                SetProperty(_listaDatosProducto, value, NameOf(ListaDatosProducto))
                If ComandoGuardarUbicacion IsNot Nothing Then
                    ComandoGuardarUbicacion.NotificarCambios()
                End If
            End Set
        End Property
        Private _codigoDeposito As String
        Public Property CodigoDeposito As String
            Get
                Return _codigoDeposito
            End Get
            Set(value As String)
                SetProperty(_codigoDeposito, value, NameOf(CodigoDeposito))
                If ComandoBuscarDepsosito IsNot Nothing Then
                    ComandoBuscarDepsosito.NotificarCambios()
                End If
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
        Private _codigoProducto As String
        Public Property CodigoProducto As String
            Get
                Return _codigoProducto
            End Get
            Set(value As String)
                SetProperty(_codigoProducto, value, NameOf(CodigoProducto))
                If ComandoBuscarCodigo IsNot Nothing Then
                    ComandoBuscarCodigo.NotificarCambios()
                End If
            End Set
        End Property
        Private _ubicacion As String
        Public Property Ubicacion As String
            Get
                Return _ubicacion
            End Get
            Set(value As String)
                SetProperty(_ubicacion, value, NameOf(Ubicacion))
                If ComandoBuscarCodigo IsNot Nothing Then ComandoBuscarCodigo.NotificarCambios()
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
                If ComandoBuscarDepsosito IsNot Nothing Then ComandoBuscarDepsosito.NotificarCambios()
                If ComandoInvocarEscaner IsNot Nothing Then ComandoInvocarEscaner.NotificarCambios()
            End Set
        End Property
        Private _habilitarCodigoUbicacion As Boolean = False
        Public Property HabilitarCodigoUbicacion As Boolean
            Get
                Return _habilitarCodigoUbicacion
            End Get
            Set(value As Boolean)
                SetProperty(_habilitarCodigoUbicacion, value, NameOf(HabilitarCodigoUbicacion))
                If ComandoInvocarEscaner IsNot Nothing Then ComandoInvocarEscaner.NotificarCambios()
            End Set
        End Property
        Private _habilitarCodigoProducto As Boolean
        Public Property HabilitarCodigoProducto As Boolean
            Get
                Return _habilitarCodigoProducto
            End Get
            Set(value As Boolean)
                SetProperty(_habilitarCodigoProducto, value, NameOf(HabilitarCodigoProducto))
                If ComandoInvocarEscanerCodigoProducto IsNot Nothing Then ComandoInvocarEscanerCodigoProducto.NotificarCambios()

            End Set
        End Property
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

            ListaDatosProducto = New ObservableCollection(Of ListaProducto)


            ComandoBuscarDepsosito = New RelayCommand(AddressOf ComandoOrquestadorBuscarDeposito, Function() Not String.IsNullOrWhiteSpace(CodigoDeposito) AndAlso HabilitarCodigoDeposito)
            ComandoBuscarCodigo = New RelayCommand(AddressOf ComandoOrquestadorBuscarCodigo, Function() Not String.IsNullOrWhiteSpace(CodigoProducto) AndAlso Not String.IsNullOrWhiteSpace(Ubicacion))
            ComandoEliminarProducto = New RelayCommandConParametro(Of ListaProducto)(AddressOf Eliminarproducto)
            ComandoResetearValores = New RelayCommand(AddressOf EjecutarComandoResetearValores)
            ComandoInvocarEscaner = New RelayCommand(AddressOf AbrirEscanerQr, Function() HabilitarCodigoDeposito OrElse HabilitarCodigoUbicacion)
            ComandoInvocarEscanerCodigoProducto = New RelayCommand(AddressOf EscanerBuscarCodigoProducto, Function() HabilitarCodigoProducto)
            ComandoValidarUbicacion = New RelayCommand(AddressOf EjecutarComandoValidarUbicacion)
            ComandoGuardarUbicacion = New RelayCommand(AddressOf ComandoOrquestadorInsertarUbicacion, Function() ListaDatosProducto.Any)
            AddHandler ListaDatosProducto.CollectionChanged, Sub() ComandoGuardarUbicacion?.NotificarCambios()
            ComandoRegresar = New RelayCommand(AddressOf IntentarSalir)
        End Sub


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

#End Region


#Region "Los Orquestadores"
        'Para buscar el codigo del deposito
        Private Async Function OrquestadorBuscarDeposito() As Task(Of Boolean)
            Dim _exitoso As Boolean = False

            Await EjecutarOrquestador(Async Function(Token)

                                          'llamamos al buscador
                                          If Not Await BuscarCodigoDeposito(Token) Then
                                              Return
                                          End If
                                          'si todo fue correcto, habilitamos los controladores
                                          HabilitarUbicacion()
                                          _exitoso = True
                                      End Function,
Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))
            Return _exitoso

        End Function


        'Para buscar el codigo del producto

        Private Async Function OrquestadorBuscarCodigo() As Task

            Await EjecutarOrquestador(Async Function(Token)
                                          'validamos el codigo del producto
                                          ValidarCodigoProducto()
                                          'Verificamos el metodo de la ubicacion del producto
                                          If Not Await MetodoUbicacionProducto(Token) Then Return
                                          'Verificamos el metodo de Buscar Codigo
                                          If Not Await MetodoBuscarCodigoProducto(Token) Then
                                              _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                                              Return
                                          End If

                                          'si todo esta bien, enfocamos
                                          ResetearBusquedaCodigo()
                                      End Function,
Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))



        End Function

        'Para insertar las ubicaciones

        Private Async Function OrquestadorInsertarUbicacion() As Task
            'preguntamos al usuario si quiere guardar
            If Not Await _dilogService.ConfirmarAsync("¿Desea actualizar la ubicacion de los productos?", "Información") Then Return
            Await EjecutarOrquestador(Async Function(Token)
                                          'Ejecutamos el proceso de guardar
                                          Await GuardarUbicacionProducto(Token)

                                      End Function,
Sub(Mensaje, Titulo) _dilogService.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dilogService.MostrarErrorAsync(Mensaje, Titulo))



        End Function




#End Region
        Private Async Sub IntentarSalir()
            Await EjecutarIntentarSalir()
        End Sub

        'En caso de que se intente salir con datos, entonces se verifica
        Public Async Function EjecutarIntentarSalir() As Task
            If Busy Then Return
            'Verficamos que no existan datos en la lista para evitar preguntas
            If ListaDatosProducto IsNot Nothing AndAlso ListaDatosProducto.Any Then
                Dim Confirmar As Boolean = Await _dilogService.ConfirmarAsync("Aun tienes datos por registrar ¿deseas salir?", "Confimación")
                'Si es falso, entonces retornamos
                If Not Confirmar Then Return
                'si la respuesta es correcta, reseteamos
                ResetearValores()
            End If
            'llamamos el servicio
            Await _navegacion.RegresarAsync()

        End Function




#Region "Los metodos Privados"

        'En esta parte mandamos a actualizar en la base de datos. Si todo esta bien, se retorna true
        Private Async Function ProcesoActualizarUbicacion(Datos As IEnumerable(Of DatosInsertarUbicacionProducto),
                                                          Cts As CancellationToken) As Task(Of ResultadoSql)

            Dim resultado = Await _servicio.ServicioInsertarUbicacion(Datos, Cts)
            If Not resultado.Exitoso Then
                Await _dilogService.MostrarErrorAsync(resultado.MensajeError, "Error")
            End If
            Return resultado
        End Function
        'En esta parte empaquetamos los datos para insertar la ubicacion
        Private Function EmpaquetarDatosInsertarUbicacion() As IEnumerable(Of DatosInsertarUbicacionProducto)

            Return ListaDatosProducto.Select(Function(x) New DatosInsertarUbicacionProducto With {
       .CodigoDeposito = CodigoDeposito,
       .CodigoProducto = x.Codigo,
       .Ubicacion = Ubicacion
   }).ToList()

        End Function

        'En esta parte ejecutamos la funcion

        Private Async Function GuardarUbicacionProducto(Cts As CancellationToken) As Task
            'Enpaquetamos los datos
            Dim Datos = EmpaquetarDatosInsertarUbicacion()
            'En esta parte mandamos a actualizar
            Dim ResultadoActualizar = Await ProcesoActualizarUbicacion(Datos, Cts)
            'si salio mal, retornamos
            If Not ResultadoActualizar.Exitoso Then Return
            'Si salio perfecto, mandamos a resetear todo
            Await _dilogService.MostrarInformacionAsync("Productos Actualizados con exito", "Información")
            ResetearValores()
        End Function



#Region "ActualizarUbicacion"




#End Region







        Private Sub ResetearBusquedaCodigo()
            CodigoProducto = String.Empty
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
        End Sub
        Private Sub HabilitarProducto()
            HabilitarCodigoDeposito = False
            HabilitarCodigoUbicacion = False
            HabilitarCodigoProducto = True
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))

        End Sub

        Private Sub HabilitarUbicacion()
            HabilitarCodigoDeposito = False
            HabilitarCodigoUbicacion = True
            _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbUbicacion))

        End Sub

        Private Async Sub EjecutarComandoValidarUbicacion()
            If String.IsNullOrWhiteSpace(Ubicacion) Then Return
            Dim formatoCorrecto As Boolean = Regex.IsMatch(Ubicacion, "^[A-Za-z]\d+-[A-Za-z]\d+-[A-Za-z]\d+$")
            If formatoCorrecto Then
                HabilitarProducto()
            Else
                Await _dilogService.MostrarErrorAsync("El código de ubicación debe tener el formato exacto (Ej: P1-E1-A1).", "Formato Inválido")
            End If

        End Sub




        Private Sub ValidarCodigoProducto()
            'este codigo sirve para agregarle los 0 que le falta al codigo del producto
            If Not String.IsNullOrWhiteSpace(CodigoProducto) Then
                'Acomodamos los espacios vacios
                Dim CodigoLimpio As String = CodigoProducto.Trim()

                'Evaluamos
                If CodigoLimpio.Length < 6 AndAlso CodigoLimpio.All(AddressOf Char.IsDigit) Then
                    'acomodamos el codigo del producto
                    CodigoProducto = CodigoLimpio.PadLeft(6, "0"c)
                End If
            End If
        End Sub


        Private Async Sub EjecutarComandoResetearValores()
            'Preguntamos si vamos a resetar valores
            Dim DeseaResetear As Boolean = Await _dilogService.ConfirmarAsync("¿Desea reiniciar el proceso?", "Confirmar")
            If DeseaResetear Then ResetearValores()

        End Sub


        Private Sub ResetearValores()
            'Reiniciamos todos los
            '
            MainThread.BeginInvokeOnMainThread(
                Sub()
                    ListaDatosProducto.Clear()
                    CodigoDeposito = String.Empty
                    CodigoProducto = String.Empty
                    DescripcionDeposito = String.Empty
                    Ubicacion = String.Empty
                    HabilitarCodigoDeposito = True
                    HabilitarCodigoUbicacion = False
                    HabilitarCodigoProducto = False


                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbDeposito))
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

#Region "BuscarCodigoDeposito"
        'En esta parte se verifica el Resultado de la busqueda de datos de Deposito

        Private Async Function BuscarCodigoDeposito(Cts As CancellationToken) As Task(Of Boolean)

            'Llamamos a empaquetar los datos
            Dim DatosDeposito = DatosBuscarCodigoDeposito()

            'Llamamos al servicio

            Dim ResultadoServicio = Await BuscarServicioCodigoDeposito(DatosDeposito, Cts)

            'Si sale bien el resultado, se llena la informacion

            If Not ResultadoServicio.Exitoso Then
                Return False
            End If

            LlenarDatosBuscarCodigoDeposito(ResultadoServicio.Datos)

            Return True

        End Function

        'En esta parte se retorna el resultado del deposito
        Private Async Function BuscarServicioCodigoDeposito(Datos As DatosBuscarDeposito,
                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito))

            Dim ResultadoDeposito = Await _servicio.ServicioBuscarDeposito(Datos, Cts)
            'Si el resultado fallo, se notifica
            If Not ResultadoDeposito.Exitoso Then
                Await _dilogService.MostrarErrorAsync(ResultadoDeposito.MensajeError, "Error")
            End If
            Return ResultadoDeposito

        End Function

        'En esta parte se empaqueta los datos para llamar buscarCodigoDeposito
        Private Function DatosBuscarCodigoDeposito() As DatosBuscarDeposito

            Dim Datos As New DatosBuscarDeposito With {.CodigoDeposito = CodigoDeposito}

            Return Datos

        End Function



        'en esta parte se llena el resultado
        Private Sub LlenarDatosBuscarCodigoDeposito(DatosDeposito As ResultadoBuscarDeposito)

            DescripcionDeposito = DatosDeposito.DescripcionDeposito

        End Sub




#End Region

#Region "MetodoBuscarCodigoProducto"
        'En esta parte se comprueba el producto

        Private Async Function MetodoBuscarCodigoProducto(Cts As CancellationToken) As Task(Of Boolean)
            'primero verificamos si el producto no se encuentra en la lista
            If Await VerificarCodigoRepetidoLista() Then Return False
            'Llamamos al empaquetador
            Dim datos = EmpaquetarBuscarCodigo()
            'Buscamos el servicio
            Dim Resultado = Await BuscarServicioCodigoProducto(datos, Cts)
            'Si el resultado salio fallo, retornamos falso
            If Not Resultado.Exitoso Then Return False
            'Llenamos la lista
            LlenarListaCodigoProducto(Resultado.Datos)
            'Si todo esta bien, retornamos true
            Return True
        End Function



        'En esta parte se busca el resultado del producto

        Private Async Function BuscarServicioCodigoProducto(Datos As DatosBuscarCodigo,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))


            Dim ResultadoCodigo = Await _servicio.ServicioBuscarCodigo(Datos, Cts)
            'Si el resultado fallo, se norifica
            If Not ResultadoCodigo.Exitoso Then
                Await _dilogService.MostrarErrorAsync(ResultadoCodigo.MensajeError, "Error")
                Return ResultadoCodigo
            End If
            'Si sale bien, se retorna con el codigo que es|
            CodigoProducto = ResultadoCodigo.Datos.Codigo
            Return ResultadoCodigo

        End Function

        'En esta parte se empaqueta los datos

        Private Function EmpaquetarBuscarCodigo() As DatosBuscarCodigo

            Dim Datos As New DatosBuscarCodigo With {.CodigoProducto = CodigoProducto}
            Return Datos

        End Function

        'En esta parte se llena los datos en la lista

        Private Sub LlenarListaCodigoProducto(ResultadoDatos As ResultadoBuscarCodigo)
            Dim Lista As New ListaProducto With {.Codigo = ResultadoDatos.Codigo,
                .Producto = ResultadoDatos.Descripcion,
                .Marca = ResultadoDatos.Marca,
                .Modelo = ResultadoDatos.Modelo}

            ListaDatosProducto.Add(Lista)

        End Sub

        'En esta parte se verifica que el producto no exista en la lista. Se notifica
        Private Async Function VerificarCodigoRepetidoLista() As Task(Of Boolean)

            If ListaDatosProducto.Any(Function(X) X.Codigo = CodigoProducto) Then
                'Notificamos
                Await _dilogService.MostrarInformacionAsync("El codigo ya se encuentra registrado en la lista.", "Información")
                'hacemos que nuevamente tenga el foco
                _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                'retornamos True de repetido
                Return True
            End If
            'si no esta repetido, simplemente retornamos false

            Return False

        End Function

#End Region

#Region "MedotoUbicacionProducto"
        'En esta traemos la consulta de la ubicacion del producto


        Private Async Function MetodoUbicacionProducto(Cts As CancellationToken) As Task(Of Boolean)

            'Llamamos al empaquetador
            Dim Datos = EmpaquetarDatosconsultaUbicacionProducto()
            'llamamos el servicio
            Dim ResultadoServicio = Await BuscarServicioConsultaUbicacionProducto(Datos, Cts)
            If Not ResultadoServicio.Exitoso Then
                Await _dilogService.MostrarErrorAsync(ResultadoServicio.MensajeError, "Error")
                Return False
            End If
            'Realizamos la comprobacion
            If Not Await ComprobarUbicacionProducto(ResultadoServicio.Datos) Then Return False
            'Si todos los pasos salen bien, retornamos true
            Return True

        End Function



        Private Async Function BuscarServicioConsultaUbicacionProducto(Datos As DatosConsultarUbicacion,
                                                                       Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion))

            'Buscamos el resultado
            Dim Resultado = Await _servicio.ServicioBuscarUbicacionCodigo(Datos, Cts)
            Return Resultado
        End Function

        'En esta parte empaquetamos los datos para la consulta de ubicacion de producto

        Private Function EmpaquetarDatosconsultaUbicacionProducto() As DatosConsultarUbicacion

            Dim Datos As New DatosConsultarUbicacion With {.CodigoDeposito = CodigoDeposito,
                .CodigoProducto = CodigoProducto}
            Return Datos

        End Function

        'En esta parte comprobamos el resultado de buscar la ubicacion del producto
        Private Async Function ComprobarUbicacionProducto(Datos As ResultadoConsultarUbicacion) As Task(Of Boolean)


            'Si la ubicacion en la misma que ya esta registrada, entonces se notifica y no se permite avanzar
            If Datos IsNot Nothing AndAlso Datos.Ubicacion = Ubicacion Then
                Await _dilogService.MostrarErrorAsync($"El código {CodigoProducto} ya se encuentra registrado en esta ubicación.", "Error")
                Return False
            End If


            'Si la ubicacion es diferencia a la que se esta registrando, entonces tira una alerta
            If Datos IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(Datos.Ubicacion) AndAlso Datos.Ubicacion <> Ubicacion Then
                'Solo notificamos para que se tenga presente, pero aun se podra actualizar el producto a la nueva ubicacion
                Dim deseaContinuar As Boolean = Await _dilogService.ConfirmarAsync(
                $"El código {CodigoProducto} ya se encuentra registrado en la ubicación {Datos.Ubicacion}. ¿Desea actualizarlo a la nueva ubicación?",
                "Ubicación Diferente")
                If Not deseaContinuar Then
                    'Llamamos a la mensajeria
                    _mensajeria.Enviar(New MensajeriaEnfocar(Enfocar.TbCodigo))
                    Return False
                End If
            End If
            Return True

        End Function

#End Region

#Region "Escaner"
        'En esta parte invocamos el escaner y nos traemos el resultado

        Private Async Sub AbrirEscanerQr()
            If _EstaEscaneando Then Return
            _EstaEscaneando = True

            Try
                'desenfocamos en caso de escanear
                _mensajeria.Enviar(New MensajeriaDesenfocarAsignarUbicacion(Enfocar.TbDeposito))

                Dim codigoLeido As String = Await _lectorQr.MostrarVentanaEscaner(Function(Codigo) Codigo.StartsWith(ReglaQR))

                If String.IsNullOrEmpty(codigoLeido) Then Return
                'Si escanea el qr, lo separamos
                Dim partes As String() = codigoLeido.Split(separator, StringSplitOptions.RemoveEmptyEntries)

                If partes.Length = 3 Then
                    ' Asignamos automáticamente los valores a las propiedades de tu pantalla
                    CodigoDeposito = partes(1)
                    Ubicacion = partes(2)

                    If Not Await OrquestadorBuscarDeposito() Then Return

                    EjecutarComandoValidarUbicacion()
                Else
                    Await _dilogService.MostrarErrorAsync("El formato del QR es incorrecto.", "Error")
                End If
            Finally
                _EstaEscaneando = False
            End Try


        End Sub

        'En esta parte usamos el escaner para buscar el codigo del producto

        Private Async Sub EscanerBuscarCodigoProducto()
            If _EstaEscaneando Then Return
            _EstaEscaneando = True

            Try
                'Enviamos para desenfocar
                _mensajeria.Enviar(New MensajeriaDesenfocarAsignarUbicacion(Enfocar.TbCodigo))
                Await Task.Delay(200)
                'En esta parte invocamos el escaner con la regla
                'El tamaño del texto debe ser exacto en 6
                Dim CodigoLeido As String = Await _lectorQr.MostrarVentanaEscaner(Function(Codigo) Codigo.Length = 6 AndAlso
                                                                                  Not Codigo.StartsWith(ReglaQR) AndAlso
                                                                                  Codigo.All(AddressOf Char.IsDigit))

                'si retorna vacio, se sale del metodo
                If String.IsNullOrEmpty(CodigoLeido) Then Return

                'Si todo esta bien, entonces invocamos el orquetador

                CodigoProducto = CodigoLeido

                Await OrquestadorBuscarCodigo()

            Finally
                _EstaEscaneando = False
            End Try

        End Sub


#End Region






#End Region





    End Class



End Namespace

