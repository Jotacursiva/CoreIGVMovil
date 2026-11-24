Imports System.Collections.ObjectModel
Imports System.Threading
Imports CoreIGVMovil.Logica
Imports CoreIGVMovil.RecepcionCanastoModels.RecepcionCanastoModels

Namespace Core
    Public Class RecepcionCanastoViewModels
        Inherits VMBASE

#Region "Los Binding"

        Private _listaCodigos As ObservableCollection(Of ListaProducto)
        Public Property ListaCodigos As ObservableCollection(Of ListaProducto)
            Get
                Return _listaCodigos
            End Get
            Set(value As ObservableCollection(Of ListaProducto))
                SetProperty(_listaCodigos, value, NameOf(ListaCodigos))
            End Set
        End Property



#End Region



#Region "Los Comandos"





#End Region




#Region "El Public Sub"

        Private _dialogService As IdialogService
        Private _lectorQr As IInvocadorLectorQr
        Private _mensajeria As IMessenger
        Private _servicio As IRecepcionCanastoServicio
        Public Sub New(DialogService As IdialogService,
                       LectorQr As IInvocadorLectorQr,
                       Mensajeria As IMessenger,
                       Servicio As IRecepcionCanastoServicio)
            _dialogService = DialogService
            _lectorQr = LectorQr
            _mensajeria = Mensajeria
            _servicio = Servicio


            ListaCodigos = New ObservableCollection(Of ListaProducto)



        End Sub


#End Region




#Region "Los metodos privados"



        'Se busca el resultado en la base de datos
        Private Async Function AccionBuscarDatosCodigoBaseDatos(Datos As DatosBuscarCodigo,
                                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
            'En esta parte llamamos el servicio

            Dim Resultado = Await _servicio.ServicioConsultaSqlCodigo(Datos, Cts)
            'Evaluamos el resultado
            If Not Resultado.Exitoso Then
                Await _dialogService.MostrarErrorAsync(Resultado.MensajeError, "Error")
            End If
            Return Resultado

        End Function

        'Se empaqueta los datos para DatosBuscarCodigo
        Private Function EmpaquetarDatosBuscarCodigo(Codigo As String) As (Datos As DatosBuscarCodigo, EsValido As Boolean)
            If String.IsNullOrWhiteSpace(Codigo) Then
                Return (Nothing, False)
            End If

            Dim Datos As New DatosBuscarCodigo With {
        .Codigo = Codigo.Trim()
    }

            Return (Datos, True)
        End Function





#End Region








    End Class



End Namespace

