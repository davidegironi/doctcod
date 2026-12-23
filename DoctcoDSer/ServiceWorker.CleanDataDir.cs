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
        private bool cleanDataDirEnabled = false;
        private string cleanDataDirCronTab = "* * * * *";
        private DateTime cleanDataDirNextOccurrence = DateTime.Now;

        /// <summary>
        /// Load parameters
        /// </summary>
        private void CleanDataDirLoad()
        {
            cleanDataDirEnabled = Convert.ToBoolean(ConfigurationManager.AppSettings["cleanDataDirEnabled"]);
            cleanDataDirCronTab = ConfigurationManager.AppSettings["cleanDataDirCronTab"];
            cleanDataDirNextOccurrence = DateTime.Now;
        }

        /// <summary>
        /// Runner check
        /// </summary>
        private void CleanDataDirDo()
        {
            DoCrontabRunner(CleanDataDir, cleanDataDirEnabled, cleanDataDirCronTab, ref cleanDataDirNextOccurrence);
        }

        /// <summary>
        /// Clean data dirs
        /// </summary>
        private void CleanDataDir()
        {
            try
            {
                string[] messages = new string[] { };
                string[] errors = new string[] { };

                //clean the patient datadir
                if (Directory.Exists(patientsDatadir))
                {
                    log.Info("Cleaning Patient Data folder \"" + patientsDatadir + "\"...");
                    CleanDir.CleanPatientDir(patientsDatadir, doSecureDelete, ref messages, ref errors);
                    foreach (string message in messages)
                        log.Info(message);
                    foreach (string error in errors)
                        log.Error(error);
                }
                else
                    log.Error("Patient Data folder does not exist or is inaccessible: \"" + patientsDatadir + "\".");

                //clean the patient attachment dir
                if (Directory.Exists(patientsAttachmentsdir))
                {
                    log.Info("Cleaning Patient Attachments folder \"" + patientsAttachmentsdir + "\"...");
                    CleanDir.CleanPatientAttachmentsDir(patientsAttachmentsdir, doSecureDelete, ref messages, ref errors);
                    foreach (string message in messages)
                        log.Info(message);
                    foreach (string error in errors)
                        log.Error(error);
                }
                else
                    log.Error("Patient Attachments folder does not exist or is inaccessible: \"" + patientsAttachmentsdir + "\".");
            }
            catch (Exception ex)
            {
                log.Error("Exception happened running CleanDataDir", ex);
            }
        }
    }
}
