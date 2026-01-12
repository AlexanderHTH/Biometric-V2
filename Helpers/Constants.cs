namespace BiometricService.Helpers
{
    public static class Constants
    {
        public enum Langs
        {
            UILANG_EN = 0, //==0 english
            UILANG_SC = 1, //==1 simplified Chinese
            UILANG_TC = 2, //==2 taiwan chinese
            UILANG_JAPAN = 3, //==3 japanese
            UILANG_NKR = 4, //==4 north korean
            UILANG_SKR = 5, //==5 south korean
            UILANG_THAI = 6, //==6 thai
            UILANG_INDONESIA = 7, //==7 Indonesian
            UILANG_VIETNAM = 8, //==8 Vietnamese
            UILANG_SPA = 9, //==9 Spanish
            UILANG_FAN = 10, //==10 French
            UILANG_POR = 11, //==11 Portuguese
            UILANG_GEN = 12, //==12 German
            UILANG_RUSSIA = 13, //==13 Russian
            UILANG_TUR = 14, //==14 Turkish
            UILANG_ITALIAN = 15, //==15 Italian
            UILANG_CZECH = 16, //==16 Czech
            UILANG_ALB = 17, //==17 Arabic
            UILANG_PARSI = 18//==18 Farsi
        }
        public enum VerifyMode
        {
            VERIFY_KIND_FP_CARD_PWD = 0, //==0 Rfid card or Fingerprint or Password
            VERIFY_KIND_CARD_ADD_FP = 1, //==1 Rfid card and Fingerprint
            VERIFY_KIND_PWD_ADD_FP = 2, //==2 Password and Fingerprint
            VERIFY_KIND_CARD_ADD_FP_ADD_PWD = 3, //==3 Rfid card and Fingerprint and Password
            VERIFY_KIND_CARD_ADD_PWD = 4, //==4 Rfid card and Password
        };
    }
}
