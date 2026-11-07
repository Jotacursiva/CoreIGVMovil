

Imports System.Collections.ObjectModel
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports Microsoft.Extensions.Primitives
Imports System.Threading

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



#End Region


#Region "Los comandos"

        Public ReadOnly ComandoBuscarProducto As RelayCommand


#End Region






#Region "El Public Sub New"

        Private ReadOnly _lectorQr As IInvocadorLectorQr
        Private ReadOnly _servicio As IConsultorDeProductosServicio
        Private ReadOnly _dialog As IdialogService

        Public Sub New(LectorQr As IInvocadorLectorQr,
                       Servicio As IConsultorDeProductosServicio,
                       Dialog As IdialogService)
            _lectorQr = LectorQr
            _servicio = Servicio
            _dialog = Dialog
            ListaProductos = New ObservableCollection(Of ListaProducto)



        End Sub



#End Region


#Region "Orquestadores"

        Private Async Function OrquestadorBuscarProducto() As Task

            Await EjecutarOrquestador(Async Function(Token)
                                          Await ProcesoBuscarProducto(Token)

                                      End Function,
Sub(Mensaje, Titulo) _dialog.MostrarInformacionAsync(Mensaje, Titulo),
Sub(Mensaje, Titulo) _dialog.MostrarErrorAsync(Mensaje, Titulo))



        End Function


#End Region



#Region "Codigo y funciones"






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
                        .Modelo = D.Modelo}
                    ListaProductos.Add(Lista)
                Next
            End If


        End Sub



#End Region













    End Class


End Namespace

