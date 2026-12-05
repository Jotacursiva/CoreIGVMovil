
Namespace Core


    Public Enum TipoPlataforma
        Desconocido = 0
        Windows = 1
        Android = 2
    End Enum

    Public Interface IContextoPlataforma

        ReadOnly Property Plataforma As TipoPlataforma
        ReadOnly Property CodigoPlataformaSql As String
        ReadOnly Property IsWindows As Boolean
        ReadOnly Property IsAndroid As Boolean
        ReadOnly Property IsEscritorio As Boolean
        ReadOnly Property IsMovil As Boolean
        ReadOnly Property UsaCamaraEscaner As Boolean

    End Interface


End Namespace

