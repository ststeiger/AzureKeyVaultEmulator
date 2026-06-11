
namespace GeekTools
{


    public class WebTools
    {

        private static Microsoft.AspNetCore.Hosting.IWebHostEnvironment s_appEnvironment;


        public static void Configure(Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
        {
            s_appEnvironment = env;

            //System.Console.WriteLine(s_appEnvironment.EnvironmentName);
            //System.Console.WriteLine(s_appEnvironment.ApplicationName);
            //System.Console.WriteLine(s_appEnvironment.ContentRootPath);
            //System.Console.WriteLine(s_appEnvironment.WebRootPath);

            //System.Console.WriteLine(s_appEnvironment.ContentRootFileProvider);
            //System.Console.WriteLine(s_appEnvironment.WebRootFileProvider);
        }


        public static string MapPath(string dir)
        {
            System.Console.WriteLine(s_appEnvironment.ContentRootPath);
            System.Console.WriteLine(s_appEnvironment.WebRootPath);

            if (dir == null)
                return null;

            if (dir.StartsWith(""))
            {
                dir = dir.Substring(1);
                if (dir.StartsWith("/"))
                    dir = dir.Substring(1);

                dir = System.IO.Path.Combine(s_appEnvironment.WebRootPath, dir);
            }

            dir = dir.Replace('/', System.IO.Path.DirectorySeparatorChar);
            dir = System.IO.Path.GetFullPath(dir);

            return dir;
        }


    }


}
