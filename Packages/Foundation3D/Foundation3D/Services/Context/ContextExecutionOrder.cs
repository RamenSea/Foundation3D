namespace RamenSea.Foundation3D.Services.Context {
    public static class ContextExecutionOrder {
        public const int APP_HOST = -100000;
        public const int SCENE_HOST = APP_HOST + 1;
        public const int AFTER_HOSTS = SCENE_HOST + 1;
    }
}