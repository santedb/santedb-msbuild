using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using SanteDB.Core.Data;
using SanteDB.PakMan.Repository;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SanteDB.BuildTasks
{
    /// <summary>
    /// Download SanteDB applets
    /// </summary>
    /// <example>Include 
    /// <code><![CDATA[
    ///     <ItemGroup>
    ///         <SanteDBApplet Include="org.santedb.core" Version="3.0.2030" />
    ///     </ItemGroup>
    ///     
    ///     <Target Name="_IncludeAppletsToInstall">
    ///         <SanteDBIncludeApplets InputApplets="@(SanteDBApplet)" TargetDirectory="$(TargetPath)\applets" />
    ///     </Target>
    /// ]]></code>
    /// </example>
    public class IncludeAppletsTask : Microsoft.Build.Utilities.Task
    {

        #region Parameters

        /// <summary>
        /// The input applets
        /// </summary>
        [Required]
        public ITaskItem[] InputApplets
        {
            get;
            set;
        }

        /// <summary>
        /// The input applets
        /// </summary>
        [Output]
        public ITaskItem[] ResolvedApplets
        {
            get;
            set;
        }

        /// <summary>
        /// Target directory where applets should be placed
        /// </summary>
        public String TargetDirectory
        {
            get;
            set;
        }
        /// <summary>
        /// Execute the pakman libraries to fetch or obtain the PAK files based on user settings
        /// </summary>
        public override bool Execute()
        {
            if (this.InputApplets == null)
            {
                Log.LogError("Input applets must be specified");
                return false;
            }

            var resolvedApplets = new LinkedList<ITaskItem>();


            foreach (ITaskItem inputapplet in InputApplets)
            {
                string appletname = inputapplet.GetMetadata("Identity");
                string version = inputapplet.GetMetadata("Version");
                
                try
                {
                    if (!Version.TryParse(version, out var appletVersion))
                    {
                        Log.LogError($"Applet version is invalid - must be in format [Major].[Minor].[Build].[Revision]");
                    }

                    // Attempt to locate the applet
                    Log.LogMessage(MessageImportance.Low, $"Fetching {appletname}/{version} from any source");
                    var package = PackageRepositoryUtil.GetFromAny(appletname, appletVersion);

                    using (var tfs = new TemporaryFileStream())
                    {
                        package.Save(tfs);
                        tfs.Seek(0, SeekOrigin.Begin);

                        if (!String.IsNullOrEmpty(this.TargetDirectory))
                        {
                            if (!Directory.Exists(Path.GetDirectoryName(this.TargetDirectory)))
                            {
                                Log.LogMessage(MessageImportance.Normal, $"Creating target directory {this.TargetDirectory}");
                                Directory.CreateDirectory(this.TargetDirectory);
                            }

                            var targetFileName = Path.Combine(this.TargetDirectory, $"{appletname}-{appletVersion}.pak");
                            Log.LogMessage(MessageImportance.Normal, $"Copying {appletname} v. {appletVersion} > {targetFileName}");
                            using (var fs = File.Create(targetFileName))
                            {
                                tfs.CopyTo(fs);
                            }
                        }

                    }

                    if (this.ResolvedApplets != null)
                    {
                        var resolvedItem = new TaskItem(inputapplet);
                        resolvedItem.SetMetadata("Version", package.Version); // Set the actual version that was resolved (as pakman will find a newer compatible version)
                        resolvedApplets.AddLast(resolvedItem);
                    }

                }
                catch (Exception ex)
                {
                    Log.LogError($"Could not resolve {appletname} version {version}");
                }
            }
            this.ResolvedApplets = resolvedApplets.ToArray();
            return Log.HasLoggedErrors;

        }
        #endregion

    }
}
