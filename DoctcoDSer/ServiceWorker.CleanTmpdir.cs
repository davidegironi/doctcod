#region License
// Copyright (c) 2020 Davide Gironi
//
// Please refer to LICENSE file for licensing information.
#endregion

using DG.DoctcoD.Helpers;
using System;
using System.Configuration;
using System.IO;

namespace DG.DoctcoD.Service
{
    public partial class ServiceWorker
    {
        private bool cleanTmpdirEnabled = false;
        private string cleanTmpdirCronTab = "* * * * *";
        private DateTime cleanTmpdirNextOccurrence = DateTime.Now;

        /// <summary>
        /// Load parameters
        /// </summary>
        private void CleanTmpdirLoad()
        {
            cleanTmpdirEnabled = Convert.ToBoolean(ConfigurationManager.AppSettings["cleanTmpdirEnabled"]);
            cleanTmpdirCronTab = ConfigurationManager.AppSettings["cleanTmpdirCronTab"];
            cleanTmpdirNextOccurrence = DateTime.Now;
        }

        /// <summary>
        /// Runner check
        /// </summary>
        private void CleanTmpdirDo()
        {
            DoCrontabRunner(CleanTmpdir, cleanTmpdirEnabled, cleanTmpdirCronTab, ref cleanTmpdirNextOccurrence);
        }

        /// <summary>
        /// Clean temporary folder
        /// </summary>
        private void CleanTmpdir()
        {
            try
            {
                string[] messages = new string[] { };
                string[] errors = new string[] { };

                //clean the tmpdir
                if (Directory.Exists(tmpdir))
                {
                    log.Info("Cleaning Temporary folder \"" + tmpdir + "\"...");
                    CleanDir.CleanTmpdir(tmpdir, doSecureDelete, -2, ref messages, ref errors);
                    foreach (string message in messages)
                        log.Info(message);
                    foreach (string error in errors)
                        log.Error(error);
                }
                else
                    log.Error("Temporary folder does not exist or is inaccessible: \"" + tmpdir + "\".");
            }
            catch (Exception ex)
            {
                log.Error("Exception happened running CleanTmpdir", ex);
            }
        }
    }
}
