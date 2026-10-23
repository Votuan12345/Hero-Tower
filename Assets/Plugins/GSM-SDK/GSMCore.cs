using GSM.Models;
using GSM.Resolvers;
using MessagePack;
using MessagePack.Resolvers;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GSM.Core
{
    public class GSMCore : GSMMonoBehaviour
    {
        private readonly IGSMRequestResolver requestResolver = new GSMRequestResolver();
        private readonly IGSMResponseResolver responseResolver = new GSMResponseResolver();
        private bool isDecoy = false;
        private static GSMCore instance;
        public static GSMCore Instance
        {
            get
            {
#if UNITY_EDITOR
                if (!EditorApplication.isPlaying)
                {
                    return instance;
                }
#endif
                if (instance == null)
                {
                    Debug.LogError("GSM is NOT set up!!! Please drag GSMObject to the scene and fill in appId");
                    instance = new GameObject("GSM Decoy").AddComponent<GSMCore>();
                    instance.isDecoy = true;
                }
                return instance;
            }
        }
        #region Init MessagePack
        // Start is called before the first frame update
        static bool serializerRegistered = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            if (!serializerRegistered)
            {
                StaticCompositeResolver.Instance.Register(
                     GeneratedResolver.Instance,
                     GeneratedResolverExtend.Instance,
                     StandardResolver.Instance,
                     BuiltinResolver.Instance
                );

                var option = MessagePackSerializerOptions.Standard.WithResolver(StaticCompositeResolver.Instance);

                MessagePackSerializer.DefaultOptions = option;
                serializerRegistered = true;
            }
        }
#if UNITY_EDITOR


        [UnityEditor.InitializeOnLoadMethod]
        static void EditorInitialize()
        {
            Initialize();
        }

#endif
        #endregion


        protected override void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance.isDecoy)
            {
                Destroy(instance.gameObject);
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            if (isDecoy)
            {
                return;
            }
            SetRequestContentType(RequestContentType.MessagePack);
            base.Awake();
        }
        public override IGSMRequestResolver GetRequestResolver()
        {
            return requestResolver;
        }


        public override IGSMResponseResolver GetResponseResolver()
        {
            return responseResolver;
        }

        public override LoginInfo GetLoginInfo(string appId)
        {
            int os = Platform.ANDROID;
#if UNITY_ANDROID
                    os = Platform.ANDROID;
#elif UNITY_IOS
                    os = Platform.IOS;
#elif UNITY_WEBGL
                    os = Platform.WEBGL;
#endif
            var loginInfo = new LoginInfo(appId, os);
            return loginInfo;
        }
    }
}