
namespace libWebAppBasics
{


    public class ExceptionHelper
    {


        public static async System.Threading.Tasks.Task<string> JsonizeErrorAsync(System.Exception ex)
        {
            string? ret = null;
            System.Exception thisError = ex;

            using (System.IO.MemoryStream ms = new System.IO.MemoryStream())
            {
                await using (System.Text.Json.Utf8JsonWriter jw = new System.Text.Json.Utf8JsonWriter(ms,
                    new System.Text.Json.JsonWriterOptions() { Indented = true }
                ))
                {
                    jw.WriteStartObject();
                    jw.WriteStartObject();

                    int objectCount = 0;

                    while (thisError != null)
                    {
                        jw.WriteStartObject();
                        ++objectCount;

                        jw.WritePropertyName("message");

                        jw.WriteStringValue(thisError.Message);

                        if (thisError.StackTrace != null)
                        {
                            jw.WritePropertyName("stackTrace");
                            jw.WriteStringValue(thisError.StackTrace);
                        }

                        if (thisError.Source != null)
                        {
                            jw.WritePropertyName("source");  // aka Assembly
                            jw.WriteStringValue(thisError.Source);
                        }


                        jw.WritePropertyName("name");
                        jw.WriteStringValue(thisError.GetType().FullName);

                        jw.WritePropertyName("hResult");
                        jw.WriteNumberValue(thisError.HResult);

                        if (thisError.Data != null && thisError.Data.Keys.Count > 0)
                        {
                            jw.WritePropertyName("data"); // System.Collections.IDictionary

                            // Use JsonSerializer to serialize the data to a JSON string
                            string dataJson = System.Text.Json.JsonSerializer.Serialize(thisError.Data,
                                new System.Text.Json.JsonSerializerOptions
                                {
                                    WriteIndented = true
                                }
                            );

                            jw.WriteRawValue(dataJson);
                        } // End if (thisError.Data != null && thisError.Data.Keys.Count > 0) 

                        if (thisError.HelpLink != null)
                        {
                            jw.WritePropertyName("helpLink"); // URN
                            jw.WriteStringValue(thisError.HelpLink);
                        }


                        if (thisError.InnerException != null)
                        {
                            jw.WritePropertyName("innerException");
                        } // End if (thisError.InnerException != null) 

                        thisError = thisError.InnerException!;
                    } // Whend 

                    for (int i = 0; i < objectCount; ++i)
                        jw.WriteEndObject();
                } // End Using js

                ms.Position = 0;

                using (System.IO.StreamReader reader = new System.IO.StreamReader(ms, System.Text.Encoding.UTF8))
                {
                    ret = await reader.ReadToEndAsync();
                } // End Using reader 

            } // End Using ms 

            return ret;
        } // End Sub JsonizeErrorAsync



        /*
        public static string JsonizeError(System.Exception ex)
        {
            System.Exception thisError = ex;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();

            using (System.IO.TextWriter tw = new System.IO.StringWriter(sb))
            {

                using (Newtonsoft.Json.JsonTextWriter jw = new Newtonsoft.Json.JsonTextWriter(tw))
                {
                    jw.Formatting = Newtonsoft.Json.Formatting.Indented;

                    int objectCount = 0;

                    while (thisError != null)
                    {
                        jw.WriteStartObject();
                        ++objectCount;

                        jw.WritePropertyName("message");
                        jw.WriteValue(thisError.Message);

                        if (thisError.StackTrace != null)
                        {
                            jw.WritePropertyName("stackTrace");
                            jw.WriteValue(thisError.StackTrace);
                        }

                        if (thisError.Source != null)
                        {
                            jw.WritePropertyName("source");  // aka Assembly
                            jw.WriteValue(thisError.Source);
                        }

                        jw.WritePropertyName("name");
                        jw.WriteValue(thisError.GetType().FullName);

                        jw.WritePropertyName("hResult");
                        jw.WriteValue(thisError.HResult);

                        if (thisError.Data != null && thisError.Data.Keys.Count > 0)
                        {
                            jw.WritePropertyName("data"); // System.Collections.IDictionary
                            jw.WriteRawValue(Newtonsoft.Json.JsonConvert.SerializeObject(thisError.Data, jw.Formatting));
                        }

                        if (thisError.HelpLink != null)
                        {
                            jw.WritePropertyName("helpLink"); // URN
                            jw.WriteValue(thisError.HelpLink);
                        }

                        if (thisError.InnerException != null)
                        {
                            jw.WritePropertyName("innerException");
                        } // End if (thisError.InnerException != null) 

                        thisError = thisError.InnerException;
                    } // Whend 

                    for (int i = 0; i < objectCount; ++i)
                        jw.WriteEndObject();
                } // End Using jw 

            } // End Using tw

            string ret = sb.ToString();
            sb.Clear();
            sb = null;

            if (string.IsNullOrEmpty(ret))
                // ret = "{ \"message\": null, \"stackTrace\": null, \"innerException\": null }";
                ret = "{}";

            return ret;
        } // End Sub JsonizeError 
        */

        public static string StringifyError(System.Exception ex)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(System.Environment.NewLine);
            sb.AppendLine(System.Environment.NewLine);

            System.Exception thisError = ex;
            while (thisError != null)
            {
                sb.AppendLine(thisError.GetType().FullName);
                sb.AppendLine(thisError.Source);
                sb.AppendLine(thisError.Message);
                // sb.AppendLine(thisError.HResult);
                sb.AppendLine(thisError.StackTrace);

                if (thisError.InnerException != null)
                {
                    sb.AppendLine(System.Environment.NewLine);
                    sb.AppendLine("Inner Exception:");
                } // End if (thisError.InnerException != null) 

                thisError = thisError.InnerException;
            } // Whend 

            sb.AppendLine(System.Environment.NewLine);
            sb.AppendLine(System.Environment.NewLine);

            return sb.ToString();
        } // End Sub DisplayError 


        public static void DisplayError(System.Exception ex)
        {
            System.Console.WriteLine(System.Environment.NewLine);
            System.Console.WriteLine(System.Environment.NewLine);

            System.Exception thisError = ex;
            while (thisError != null)
            {
                System.Console.WriteLine(thisError.GetType().FullName);
                System.Console.WriteLine(thisError.Source);
                System.Console.WriteLine(thisError.Message);
                // System.Console.WriteLine(thisError.HResult);
                System.Console.WriteLine(thisError.StackTrace);

                if (thisError.InnerException != null)
                {
                    System.Console.WriteLine(System.Environment.NewLine);
                    System.Console.WriteLine("Inner Exception:");
                } // End if (thisError.InnerException != null) 

                thisError = thisError.InnerException;
            } // Whend 

            System.Console.WriteLine(System.Environment.NewLine);
            System.Console.WriteLine(System.Environment.NewLine);
        } // End Sub DisplayError 


    }


}
