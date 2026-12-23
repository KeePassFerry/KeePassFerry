using System.Collections;
using System.Linq;
using System.Reflection;
using Jayrock.JsonRpc;
using Jayrock.Services;

namespace KeePassFerry.JsonRpc
{
    internal sealed class FerryJsonRpcDispatcher : JsonRpcDispatcher
    {
        public ClientMetadata ClientMetadata;

        public FerryJsonRpcDispatcher(IService service) : base(service)
        {
        }
        
        public override IDictionary Invoke(IDictionary request, bool authorised)
        {
            var notice = Service as IJsonRpcRequestLifetimeNotice;
            if (notice != null) notice.OnStart(ClientMetadata);
            try
            {
                AddOptionalArguments(request);
                var response = base.Invoke(request, authorised);
                return response;
            }
            finally
            {
                if (notice != null) notice.OnEnd();
            }
        }

        /// <summary>
        /// Ergänzt am Ende fehlende Werte, für die die Methode einen Standardwert nennt ("bool x = true"). Jayrock verlangt
        /// sonst genau so viele Werte wie Parameter; ältere Erweiterungen senden neu hinzugekommene nicht mit.
        /// </summary>
        private void AddOptionalArguments(IDictionary request)
        {
            var args = request == null ? null : request["params"] as ICollection;
            if (args == null || args is IDictionary) return;
            string name = request["method"] as string;
            MethodInfo method = Service.GetType().GetMethods()
                .FirstOrDefault(m => m.Name == name && m.IsDefined(typeof(JsonRpcMethodAttribute), true));
            if (method == null) return;

            ParameterInfo[] missing = method.GetParameters().Skip(args.Count).ToArray();
            if (missing.Length == 0 || missing.Any(p => !p.IsOptional)) return;
            request["params"] = args.Cast<object>().Concat(missing.Select(p => p.DefaultValue)).ToArray();
        }
    }
}