Imports System.Windows.Input

Namespace Core
    Public Class RelayCommand
        Implements ICommand

        ' Delegados que guardarán la función que queremos ejecutar y la condición
        Private ReadOnly _accionEjecutar As Action
        Private ReadOnly _condicionPuedeEjecutar As Func(Of Boolean)

        ' 1. Constructor simple (Para botones que SIEMPRE están habilitados)
        Public Sub New(AccionEjecutar As Action)
            Me.New(AccionEjecutar, Nothing)
        End Sub

        ' 2. Constructor avanzado (Para botones que se habilitan/deshabilitan solos)
        Public Sub New(AccionEjecutar As Action, CondicionPuedeEjecutar As Func(Of Boolean))
            If AccionEjecutar Is Nothing Then
                Throw New ArgumentNullException(NameOf(AccionEjecutar))
            End If

            _accionEjecutar = AccionEjecutar
            _condicionPuedeEjecutar = CondicionPuedeEjecutar
        End Sub

        ' 3. REEMPLAZO: Evento estándar requerido por ICommand (Multiplataforma, sin CommandManager)
        Public Event CanExecuteChanged As EventHandler Implements ICommand.CanExecuteChanged

        Public Function CanExecute(parameter As Object) As Boolean Implements ICommand.CanExecute
            If _condicionPuedeEjecutar Is Nothing Then
                Return True
            End If

            Return _condicionPuedeEjecutar()
        End Function

        Public Sub Execute(parameter As Object) Implements ICommand.Execute
            _accionEjecutar()
        End Sub

        ' 4. Método que usarás desde tus ViewModels para actualizar el estado del botón
        Public Sub NotificarCambios()
            RaiseEvent CanExecuteChanged(Me, EventArgs.Empty)
        End Sub
        Public Class RelayCommandConParametro(Of T)
            Implements ICommand

            Private ReadOnly _ejecutar As Action(Of T)

            Public Sub New(ejecutar As Action(Of T))
                _ejecutar = ejecutar
            End Sub

            Public Event CanExecuteChanged As EventHandler Implements ICommand.CanExecuteChanged

            Public Function CanExecute(parameter As Object) As Boolean Implements ICommand.CanExecute
                Return True ' Este comando siempre estará habilitado para ejecutarse
            End Function

            Public Sub Execute(parameter As Object) Implements ICommand.Execute
                ' Convierte automáticamente el objeto que envía XAML al tipo que necesitas (ListaProducto)
                If parameter IsNot Nothing AndAlso TypeOf parameter Is T Then
                    _ejecutar(DirectCast(parameter, T))
                End If
            End Sub
        End Class
    End Class

End Namespace