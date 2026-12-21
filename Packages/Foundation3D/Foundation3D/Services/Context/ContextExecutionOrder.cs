namespace RamenSea.Foundation3D.Services.Context {
    public static class ContextExecutionOrder {
        public const int APP_HOST = -100000;
        public const int SCENE_HOST = APP_HOST + 1;
        /// <summary>
        /// The earliest order at which an object in the scene can use its services in Awake.
        /// Scripts with the default order need no attribute.
        /// </summary>
        public const int AFTER_HOSTS = SCENE_HOST + 1;
    }
}