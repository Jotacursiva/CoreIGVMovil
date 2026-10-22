Namespace Core

    Public Class ServiceMessenger
        Implements IMessenger
        Private ReadOnly _suscripciones As New Dictionary(Of Type, List(Of Tuple(Of Object, Action(Of Object))))
        Public Sub Enviar(Of TMessage)(mensaje As TMessage) Implements IMessenger.Enviar
            Dim tipo = GetType(TMessage)
            If _suscripciones.ContainsKey(tipo) Then
                Dim acciones = _suscripciones(tipo).ToList()
                For Each item In acciones
                    item.Item2.Invoke(mensaje)
                Next
            End If
        End Sub

        Public Sub Suscribir(Of TMessage)(receptor As Object, accion As Action(Of TMessage)) Implements IMessenger.Suscribir
            Dim tipo = GetType(TMessage)
            If Not _suscripciones.ContainsKey(tipo) Then
                _suscripciones(tipo) = New List(Of Tuple(Of Object, Action(Of Object)))
            End If
            Dim accionObjeto As Action(Of Object) = Sub(msg) accion(DirectCast(msg, TMessage))
            _suscripciones(tipo).Add(New Tuple(Of Object, Action(Of Object))(receptor, accionObjeto))
        End Sub

        Public Sub Desuscribir(Of TMessage)(receptor As Object) Implements IMessenger.Desuscribir
            Dim tipo = GetType(TMessage)
            If _suscripciones.ContainsKey(tipo) Then
                _suscripciones(tipo).RemoveAll(Function(item) item.Item1 Is receptor)
            End If
        End Sub
    End Class

End Namespace
