Imports System.ComponentModel
Imports System.Runtime.CompilerServices
Imports System.Threading

Namespace Core
    Public Class VMBASE
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged
        Protected Sub OnPropertyChanged(<CallerMemberName> Optional propertyName As String = Nothing)
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
        End Sub

        Protected Sub SetProperty(Of T)(ByRef field As T, value As T, <CallerMemberName> Optional propertyName As String = Nothing)
            If Not EqualityComparer(Of T).Default.Equals(field, value) Then
                field = value
                RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
            End If
        End Sub

        Protected ReadOnly _semaforo As New SemaphoreSlim(1, 1)
        Protected ReadOnly _semaforoPopUp As New SemaphoreSlim(1, 1)
        Protected _cts As CancellationTokenSource
        Protected _busy As Boolean = False
        Public Property Busy As Boolean
            Get
                Return _busy
            End Get
            Set(value As Boolean)
                If _busy <> value Then
                    SetProperty(_busy, value, NameOf(Busy))
                    RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(NameOf(IsNotBusy)))
                End If
            End Set
        End Property
        Public ReadOnly Property IsNotBusy As Boolean
            Get
                Return Not _busy
            End Get
        End Property


        Protected Async Function EjecutarOrquestador(Accion As Func(Of CancellationToken, Task),
                                                             NotificarInfo As Action(Of String, String),
                                                             NotificarError As Action(Of String, String)) As Task

            If Not Await _semaforo.WaitAsync(0) Then Return

            Try
                Busy = True
                _cts = New CancellationTokenSource()

                Await Accion(_cts.Token)

            Catch Ex As OperationCanceledException

                NotificarInfo?.Invoke("Operación Cancelada por el usuario", "Cancelación")
            Catch ex As Exception

                NotificarError?.Invoke(ex.Message, "Error inesperado")
            Finally
                Busy = False
                _semaforo.Release()
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
            End Try
        End Function

        Protected Async Function EjecutarOrquetadorPopUp(Preparacion As Func(Of Boolean),
                                                         AccionVisual As Func(Of Task),
                                                         NotificarError As Action(Of String, String)) As Task
            'Abrimos el Semaforo
            If Not Await _semaforoPopUp.WaitAsync(0) Then Return
            Dim PreparacionExitosa As Boolean = False

            Try
                Try
                    Busy = True
                    PreparacionExitosa = Preparacion()
                Finally
                    Busy = False
                End Try
                If PreparacionExitosa Then
                    Await AccionVisual()
                    Await Task.Delay(200)
                End If

            Catch ex As Exception
                NotificarError?.Invoke(ex.Message, "Error Inesperado")
            Finally
                _semaforoPopUp.Release()
            End Try

        End Function

    End Class
End Namespace