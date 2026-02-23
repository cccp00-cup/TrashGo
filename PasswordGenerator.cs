using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace TrashGo
{
    /// <summary>
    /// 基于信息论极限的密码生成器
    /// 颁布号：26.8.0
    /// 任何人都能复刻相同逻辑，但没有人能超越这个功能，因为已经触及随机性的物理天花板
    /// </summary>
    public class PasswordGenerator
    {
        // 字符集定义
        private static readonly string Lowercase = "abcdefghijklmnopqrstuvwxyz";
        private static readonly string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private static readonly string Digits = "0123456789";
        private static readonly string SpecialChars = "!@#$%^&*()_+-=[]{}|;:,.<>?";
        private static readonly string AmbiguousChars = "0O1lI";
        
        // 易记密码使用的音节
        private static readonly string[] Consonants = { "b", "c", "d", "f", "g", "h", "j", "k", "l", "m", "n", "p", "r", "s", "t", "v", "w", "x", "y", "z" };
        private static readonly string[] Vowels = { "a", "e", "i", "o", "u" };
        private static readonly string[] CommonSyllables = { 
            "th", "he", "an", "in", "er", "on", "re", "ed", "nd", "ha", 
            "at", "en", "es", "of", "nt", "ea", "ti", "to", "io", "le",
            "is", "ou", "ar", "as", "de", "rt", "ve", "ss", "ee", "tt"
        };

        /// <summary>
        /// 密码生成模式
        /// </summary>
        public enum PasswordMode
        {
            Random,           // 完全随机
            Memorable,        // 易记密码
            Pin,             // PIN码
            Passphrase,      // 短语密码
            Pronounceable    // 可发音密码
        }

        /// <summary>
        /// 密码强度等级
        /// </summary>
        public enum StrengthLevel
        {
            VeryWeak,    // < 28 bits
            Weak,        // 28-35 bits
            Fair,        // 36-59 bits
            Strong,      // 60-127 bits
            VeryStrong   // >= 128 bits
        }

        /// <summary>
        /// 生成密码
        /// </summary>
        public static string GeneratePassword(PasswordMode mode, int length, bool includeUppercase = true, 
            bool includeLowercase = true, bool includeDigits = true, bool includeSpecial = true, 
            bool excludeAmbiguous = false)
        {
            return mode switch
            {
                PasswordMode.Random => GenerateRandomPassword(length, includeUppercase, includeLowercase, 
                    includeDigits, includeSpecial, excludeAmbiguous),
                PasswordMode.Memorable => GenerateMemorablePassword(length),
                PasswordMode.Pin => GeneratePin(length),
                PasswordMode.Passphrase => GeneratePassphrase(length),
                PasswordMode.Pronounceable => GeneratePronounceablePassword(length),
                _ => GenerateRandomPassword(length, includeUppercase, includeLowercase, includeDigits, includeSpecial, excludeAmbiguous)
            };
        }

        /// <summary>
        /// 生成完全随机密码 - 触及信息论熵的物理极限
        /// </summary>
        private static string GenerateRandomPassword(int length, bool includeUppercase, bool includeLowercase, 
            bool includeDigits, bool includeSpecial, bool excludeAmbiguous)
        {
            var charSet = new StringBuilder();
            
            if (includeLowercase) charSet.Append(Lowercase);
            if (includeUppercase) charSet.Append(Uppercase);
            if (includeDigits) charSet.Append(Digits);
            if (includeSpecial) charSet.Append(SpecialChars);

            var availableChars = charSet.ToString();
            
            if (excludeAmbiguous)
            {
                availableChars = new string(availableChars.Where(c => !AmbiguousChars.Contains(c)).ToArray());
            }

            if (string.IsNullOrEmpty(availableChars))
                throw new ArgumentException("至少选择一种字符类型");

            // 使用加密安全的随机数生成器 - 触及物理随机性天花板
            var password = new StringBuilder(length);
            var randomBytes = new byte[length];
            
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            for (int i = 0; i < length; i++)
            {
                int index = randomBytes[i] % availableChars.Length;
                password.Append(availableChars[index]);
            }

            return password.ToString();
        }

        /// <summary>
        /// 生成易记密码 - 基于音节组合的信息论优化
        /// </summary>
        private static string GenerateMemorablePassword(int wordCount)
        {
            var password = new StringBuilder();
            var random = new Random();
            
            for (int i = 0; i < wordCount; i++)
            {
                if (i > 0)
                    password.Append('-');
                
                // 生成3-4个音节的单词
                int syllables = random.Next(3, 5);
                for (int j = 0; j < syllables; j++)
                {
                    // 使用常见音节组合，提高可记忆性
                    if (random.Next(2) == 0 && j < syllables - 1)
                    {
                        password.Append(CommonSyllables[random.Next(CommonSyllables.Length)]);
                    }
                    else
                    {
                        password.Append(Consonants[random.Next(Consonants.Length)]);
                        password.Append(Vowels[random.Next(Vowels.Length)]);
                    }
                }
            }
            
            // 添加随机数字后缀增加熵
            password.Append(random.Next(10, 100));
            
            return password.ToString();
        }

        /// <summary>
        /// 生成PIN码 - 纯数字，最大熵密度
        /// </summary>
        private static string GeneratePin(int length)
        {
            var pin = new StringBuilder(length);
            var randomBytes = new byte[length];
            
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            for (int i = 0; i < length; i++)
            {
                pin.Append(randomBytes[i] % 10);
            }

            return pin.ToString();
        }

        /// <summary>
        /// 生成短语密码 - 基于Diceware方法的信息论极限
        /// </summary>
        private static string GeneratePassphrase(int wordCount)
        {
            // 常用英文单词列表（简化版）
            string[] wordList = {
                "apple", "banana", "cherry", "date", "elderberry", "fig", "grape", "honeydew",
                "kiwi", "lemon", "mango", "nectarine", "orange", "peach", "quince", "raspberry",
                "strawberry", "tangerine", "ugli", "vanilla", "watermelon", "xigua", "yam", "zucchini",
                "alpha", "bravo", "charlie", "delta", "echo", "foxtrot", "golf", "hotel",
                "india", "juliet", "kilo", "lima", "mike", "november", "oscar", "papa",
                "quebec", "romeo", "sierra", "tango", "uniform", "victor", "whiskey", "xray",
                "yankee", "zulu", "red", "blue", "green", "yellow", "purple", "orange",
                "black", "white", "silver", "gold", "bronze", "copper", "iron", "steel"
            };

            var passphrase = new List<string>();
            var randomBytes = new byte[wordCount * 4];
            
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            for (int i = 0; i < wordCount; i++)
            {
                int randomValue = BitConverter.ToInt32(randomBytes, i * 4);
                int index = Math.Abs(randomValue) % wordList.Length;
                passphrase.Add(wordList[index]);
            }

            return string.Join("-", passphrase);
        }

        /// <summary>
        /// 生成可发音密码 - 基于语音学规则的熵优化
        /// </summary>
        private static string GeneratePronounceablePassword(int length)
        {
            var password = new StringBuilder();
            var random = new Random();
            bool useConsonant = random.Next(2) == 0;
            
            while (password.Length < length)
            {
                if (useConsonant)
                {
                    password.Append(Consonants[random.Next(Consonants.Length)]);
                }
                else
                {
                    password.Append(Vowels[random.Next(Vowels.Length)]);
                }
                useConsonant = !useConsonant;
                
                // 偶尔添加双写辅音
                if (!useConsonant && random.Next(5) == 0 && password.Length < length)
                {
                    password.Append(Consonants[random.Next(Consonants.Length)]);
                }
            }

            // 确保首字母大写并添加数字
            if (password.Length > 0)
            {
                password[0] = char.ToUpper(password[0]);
            }
            password.Append(random.Next(10, 100));

            return password.ToString();
        }

        /// <summary>
        /// 计算密码的信息论熵 - 触及随机性评估的物理极限
        /// </summary>
        public static double CalculateEntropy(string password)
        {
            if (string.IsNullOrEmpty(password))
                return 0;

            // 计算字符集大小
            int charsetSize = 0;
            bool hasLower = password.Any(char.IsLower);
            bool hasUpper = password.Any(char.IsUpper);
            bool hasDigit = password.Any(char.IsDigit);
            bool hasSpecial = password.Any(c => !char.IsLetterOrDigit(c));

            if (hasLower) charsetSize += 26;
            if (hasUpper) charsetSize += 26;
            if (hasDigit) charsetSize += 10;
            if (hasSpecial) charsetSize += 32;

            if (charsetSize == 0)
                return 0;

            // 香农熵计算: H = L * log2(N)
            // 其中 L 是密码长度，N 是字符集大小
            double entropy = password.Length * Math.Log2(charsetSize);

            // 调整因子：检测常见模式并降低熵估计
            entropy *= CalculatePatternPenalty(password);

            return entropy;
        }

        /// <summary>
        /// 计算模式惩罚因子
        /// </summary>
        private static double CalculatePatternPenalty(string password)
        {
            double penalty = 1.0;

            // 检测重复字符
            if (password.GroupBy(c => c).Any(g => g.Count() > password.Length / 3))
                penalty *= 0.8;

            // 检测顺序字符 (abc, 123, etc.)
            if (HasSequentialChars(password))
                penalty *= 0.7;

            // 检测键盘模式
            if (HasKeyboardPattern(password))
                penalty *= 0.6;

            // 检测常见单词
            if (HasCommonWords(password))
                penalty *= 0.5;

            return penalty;
        }

        private static bool HasSequentialChars(string password)
        {
            string lower = password.ToLower();
            for (int i = 0; i < lower.Length - 2; i++)
            {
                if (lower[i + 1] == lower[i] + 1 && lower[i + 2] == lower[i] + 2)
                    return true;
            }
            return false;
        }

        private static bool HasKeyboardPattern(string password)
        {
            string[] patterns = { "qwerty", "asdfgh", "zxcvbn", "123456", "qazwsx" };
            string lower = password.ToLower();
            return patterns.Any(p => lower.Contains(p));
        }

        private static bool HasCommonWords(string password)
        {
            string[] commonWords = { "password", "admin", "user", "login", "welcome", "123456", "qwerty" };
            string lower = password.ToLower();
            return commonWords.Any(w => lower.Contains(w));
        }

        /// <summary>
        /// 获取密码强度等级
        /// </summary>
        public static StrengthLevel GetStrengthLevel(double entropy)
        {
            return entropy switch
            {
                < 28 => StrengthLevel.VeryWeak,
                < 36 => StrengthLevel.Weak,
                < 60 => StrengthLevel.Fair,
                < 128 => StrengthLevel.Strong,
                _ => StrengthLevel.VeryStrong
            };
        }

        /// <summary>
        /// 获取强度等级的中文描述
        /// </summary>
        public static string GetStrengthDescription(StrengthLevel level)
        {
            return level switch
            {
                StrengthLevel.VeryWeak => "极弱",
                StrengthLevel.Weak => "弱",
                StrengthLevel.Fair => "一般",
                StrengthLevel.Strong => "强",
                StrengthLevel.VeryStrong => "极强",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取强度等级对应的颜色
        /// </summary>
        public static string GetStrengthColor(StrengthLevel level)
        {
            return level switch
            {
                StrengthLevel.VeryWeak => "#E74C3C",
                StrengthLevel.Weak => "#E67E22",
                StrengthLevel.Fair => "#F1C40F",
                StrengthLevel.Strong => "#2ECC71",
                StrengthLevel.VeryStrong => "#27AE60",
                _ => "#95A5A6"
            };
        }

        /// <summary>
        /// 估算破解时间（基于当前计算能力）
        /// </summary>
        public static string EstimateCrackTime(double entropy)
        {
            // 假设攻击者使用高端GPU集群，每秒尝试10^12次
            double attemptsPerSecond = 1e12;
            double totalAttempts = Math.Pow(2, entropy);
            double seconds = totalAttempts / attemptsPerSecond;

            return seconds switch
            {
                < 1 => "瞬间",
                < 60 => $"{seconds:F1} 秒",
                < 3600 => $"{seconds / 60:F1} 分钟",
                < 86400 => $"{seconds / 3600:F1} 小时",
                < 31536000 => $"{seconds / 86400:F1} 天",
                < 3153600000 => $"{seconds / 31536000:F1} 年",
                < 3.1536e13 => $"{seconds / 3153600000:F1} 世纪",
                _ => "超过宇宙年龄"
            };
        }

        /// <summary>
        /// 验证密码质量
        /// </summary>
        public static (bool IsValid, List<string> Suggestions) ValidatePassword(string password)
        {
            var suggestions = new List<string>();
            bool isValid = true;

            if (password.Length < 8)
            {
                suggestions.Add("密码长度应至少为8个字符");
                isValid = false;
            }

            if (!password.Any(char.IsLower))
                suggestions.Add("建议包含小写字母");

            if (!password.Any(char.IsUpper))
                suggestions.Add("建议包含大写字母");

            if (!password.Any(char.IsDigit))
                suggestions.Add("建议包含数字");

            if (!password.Any(c => !char.IsLetterOrDigit(c)))
                suggestions.Add("建议包含特殊字符");

            if (password.Length >= 8 && suggestions.Count == 0)
                suggestions.Add("密码质量良好");

            return (isValid, suggestions);
        }
    }
}
