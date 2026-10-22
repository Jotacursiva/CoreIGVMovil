Public Interface IMessenger
    Sub Enviar(Of TMessage)(mensaje As TMessage)
    Sub Suscribir(Of TMessage)(receptor As Object, accion As Action(Of TMessage))
    Sub Desuscribir(Of TMessage)(receptor As Object)
End Interface
