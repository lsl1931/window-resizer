using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using WindowResizer.Application.Updating;
using WindowResizer.Domain;

namespace WindowResizer.Platform.Updates
{
    internal static class GitHubReleaseJson
    {
        private static readonly Regex TagPattern = new Regex("\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        private static readonly Regex BodyPattern = new Regex("\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");

        public static ReleaseInfo Parse(string json)
        {
            string tag = ReadTag(json);
            if (string.IsNullOrEmpty(tag)) return null;

            string notes = ReadBody(json);
            List<ReleaseAssetCandidate> assets = new List<ReleaseAssetCandidate>();
            foreach (string obj in ExtractObjectsContainingKey(json, "browser_download_url"))
            {
                string name = ReadJsonStringField(obj, "name");
                string url = ReadJsonStringField(obj, "browser_download_url");
                string digest = ReadJsonStringField(obj, "digest");
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) continue;
                assets.Add(new ReleaseAssetCandidate(name, url, digest));
            }
            return new ReleaseInfo(tag, notes, assets);
        }

        internal static string ReadTag(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            Match match = TagPattern.Match(json);
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        internal static string ReadBody(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            Match match = BodyPattern.Match(json);
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        private static string Unescape(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != '\\' || i + 1 >= text.Length) { sb.Append(c); continue; }
                char next = text[++i];
                switch (next)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'u':
                        if (i + 4 < text.Length)
                        {
                            int code;
                            if (int.TryParse(text.Substring(i + 1, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture, out code))
                            {
                                sb.Append((char)code);
                                i += 4;
                                break;
                            }
                        }
                        sb.Append(next);
                        break;
                    default: sb.Append(next); break;
                }
            }
            return sb.ToString();
        }

        internal static List<string> ExtractObjectsContainingKey(string json, string key)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(json)) return result;
            string token = "\"" + key + "\"";
            int search = 0;
            while (true)
            {
                int k = json.IndexOf(token, search, StringComparison.Ordinal);
                if (k < 0) break;
                search = k + token.Length;

                int start = -1;
                bool inStringBack = false;
                int depth = 0;
                for (int i = k - 1; i >= 0; i--)
                {
                    char c = json[i];
                    if (c == '"' && (i == 0 || json[i - 1] != '\\')) inStringBack = !inStringBack;
                    if (inStringBack) continue;
                    if (c == '}') depth++;
                    else if (c == '{')
                    {
                        if (depth == 0) { start = i; break; }
                        depth--;
                    }
                }
                if (start < 0) continue;

                int end = FindMatchingBrace(json, start);
                if (end < 0) continue;
                string candidate = json.Substring(start, end - start + 1);
                if (candidate.IndexOf(token, StringComparison.Ordinal) >= 0)
                    result.Add(candidate);
            }
            return result;
        }

        private static int FindMatchingBrace(string text, int openIndex)
        {
            int depth = 0;
            bool inString = false;
            bool escape = false;
            for (int i = openIndex; i < text.Length; i++)
            {
                char c = text[i];
                if (inString)
                {
                    if (escape) { escape = false; continue; }
                    if (c == '\\') { escape = true; continue; }
                    if (c == '"') inString = false;
                    continue;
                }
                if (c == '"') { inString = true; continue; }
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        internal static string ReadJsonStringField(string objJson, string fieldName)
        {
            if (string.IsNullOrEmpty(objJson)) return null;
            int i = 0;
            while (i < objJson.Length)
            {
                while (i < objJson.Length && char.IsWhiteSpace(objJson[i])) i++;
                if (i >= objJson.Length || objJson[i] != '"') { i++; continue; }
                int keyStart = i + 1;
                int keyEnd = FindStringEnd(objJson, i);
                if (keyEnd < 0) return null;
                string key = objJson.Substring(keyStart, keyEnd - keyStart - 1);
                i = keyEnd;
                while (i < objJson.Length && (char.IsWhiteSpace(objJson[i]) || objJson[i] == ':')) i++;
                if (key == fieldName)
                {
                    if (i < objJson.Length && objJson[i] == '"')
                    {
                        int valEnd = FindStringEnd(objJson, i);
                        if (valEnd < 0) return null;
                        return Unescape(objJson.Substring(i + 1, valEnd - i - 2));
                    }
                    return null;
                }
                i = SkipJsonValue(objJson, i);
            }
            return null;
        }

        private static int FindStringEnd(string text, int quoteIndex)
        {
            bool escape = false;
            for (int i = quoteIndex + 1; i < text.Length; i++)
            {
                char c = text[i];
                if (escape) { escape = false; continue; }
                if (c == '\\') { escape = true; continue; }
                if (c == '"') return i + 1;
            }
            return -1;
        }

        private static int SkipJsonValue(string text, int start)
        {
            int i = start;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            if (i >= text.Length) return i;
            if (text[i] == '"') { int e = FindStringEnd(text, i); return e < 0 ? text.Length : e; }
            if (text[i] == '{' || text[i] == '[')
            {
                char open = text[i];
                char close = open == '{' ? '}' : ']';
                int depth = 0;
                bool inStr = false, esc = false;
                for (; i < text.Length; i++)
                {
                    char c = text[i];
                    if (inStr)
                    {
                        if (esc) { esc = false; continue; }
                        if (c == '\\') { esc = true; continue; }
                        if (c == '"') inStr = false;
                        continue;
                    }
                    if (c == '"') { inStr = true; continue; }
                    if (c == open) depth++;
                    else if (c == close) { depth--; if (depth == 0) return i + 1; }
                }
                return i;
            }
            while (i < text.Length && text[i] != ',' && text[i] != '}') i++;
            return i;
        }
    }
}
