Namespace Core

    Public Class ServiceMessenger
        Implements IMessenger

        Private ReadOnly _bloqueo As New Object()
        Private ReadOnly _suscripciones As New Dictionary(Of Type, List(Of Tuple(Of Object, Action(Of Object))))

        Public Sub Enviar(Of TMessage)(mensaje As TMessage) Implements IMessenger.Enviar
            If mensaje Is Nothing Then
                Return
            End If

            Dim tipo = GetType(TMessage)
            Dim accionesParaEjecutar As List(Of Action(Of Object)) = Nothing

            SyncLock _bloqueo
                Dim lista As List(Of Tuple(Of Object, Action(Of Object))) = Nothing
                If _suscripciones.TryGetValue(tipo, lista) AndAlso lista.Count > 0 Then
                    accionesParaEjecutar = New List(Of Action(Of Object))(lista.Count)
                    For Each item In lista
                        accionesParaEjecutar.Add(item.Item2)
                    Next
                End If
            End SyncLock

            If accionesParaEjecutar Is Nothing Then
                Return
            End If

            For Each accion In accionesParaEjecutar
                accion.Invoke(mensaje)
            Next
        End Sub

        Public Sub Suscribir(Of TMessage)(receptor As Object, accion As Action(Of TMessage)) Implements IMessenger.Suscribir
            If receptor Is Nothing OrElse accion Is Nothing Then
                Return
            End If

            Dim tipo = GetType(TMessage)
            Dim accionObjeto As Action(Of Object) = Sub(msg) accion(DirectCast(msg, TMessage))

            SyncLock _bloqueo
                Dim lista As List(Of Tuple(Of Object, Action(Of Object))) = Nothing
                If Not _suscripciones.TryGetValue(tipo, lista) Then
                    lista = New List(Of Tuple(Of Object, Action(Of Object)))()
                    _suscripciones(tipo) = lista
                End If

                lista.RemoveAll(Function(item) Object.ReferenceEquals(item.Item1, receptor))
                lista.Add(New Tuple(Of Object, Action(Of Object))(receptor, accionObjeto))
            End SyncLock
        End Sub

        Public Sub Desuscribir(Of TMessage)(receptor As Object) Implements IMessenger.Desuscribir
            If receptor Is Nothing Then
                Return
            End If

            Dim tipo = GetType(TMessage)

            SyncLock _bloqueo
                Dim lista As List(Of Tuple(Of Object, Action(Of Object))) = Nothing
                If _suscripciones.TryGetValue(tipo, lista) Then
                    lista.RemoveAll(Function(item) Object.ReferenceEquals(item.Item1, receptor))
                    If lista.Count = 0 Then
                        _suscripciones.Remove(tipo)
                    End If
                End If
            End SyncLock
        End Sub

    End Class

End Namespace
