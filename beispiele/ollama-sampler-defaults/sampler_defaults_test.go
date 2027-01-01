// Test against the original pinned Ollama trees; see README.
package openai_test

import (
	"encoding/json"
	"fmt"
	"os"
	"testing"

	"github.com/ollama/ollama/api"
	"github.com/ollama/ollama/openai"
)

func decode(t *testing.T, wire string, out any) {
	t.Helper()
	if err := json.Unmarshal([]byte(wire), out); err != nil {
		t.Fatal(err)
	}
}

func TestKnowledgeBaseSamplerDefaults(t *testing.T) {
	version := os.Getenv("KB_OLLAMA_VERSION")
	if version != "0.34.4" && version != "0.40.26" {
		t.Fatal("set KB_OLLAMA_VERSION to the pinned source version")
	}
	old := version == "0.34.4"
	profiles := []struct{ name, fields string }{
		{"omitted", ""},
		{"null", `,"temperature":null,"top_p":null`},
		{"zero", `,"temperature":0,"top_p":0`},
		{"explicit", `,"temperature":0.3,"top_p":0.7`},
	}
	for _, endpoint := range []string{"native", "chat", "completions", "responses"} {
		for _, p := range profiles {
			t.Run(endpoint+"/"+p.name, func(t *testing.T) {
				var options map[string]any
				var echo map[string]any
				var err error
				switch endpoint {
				case "native":
					var r api.ChatRequest
					fields := ""
					if p.fields != "" {
						fields = `,"options":{` + p.fields[1:] + "}"
					}
					decode(t, `{"model":"m","messages":[{"role":"user","content":"hi"}]`+fields+"}", &r)
					options = r.Options
				case "chat":
					var r openai.ChatCompletionRequest
					decode(t, `{"model":"m","messages":[{"role":"user","content":"hi"}]`+p.fields+"}", &r)
					out, e := openai.FromChatRequest(r)
					err = e
					if err == nil {
						options = out.Options
					}
				case "completions":
					var r openai.CompletionRequest
					decode(t, `{"model":"m","prompt":"hi"`+p.fields+"}", &r)
					out, e := openai.FromCompleteRequest(r)
					err, options = e, out.Options
				case "responses":
					var r openai.ResponsesRequest
					decode(t, `{"model":"m","input":"hi"`+p.fields+"}", &r)
					out, e := openai.FromResponsesRequest(r)
					err = e
					if err == nil {
						options = out.Options
					}
					response := openai.ToResponse("m", "r", "i", api.ChatResponse{Message: api.Message{Content: "synthetic"}, Done: true}, r)
					raw, e := json.Marshal(response)
					if e != nil {
						t.Fatal(e)
					}
					decode(t, string(raw), &echo)
				}
				if err != nil {
					t.Fatal(err)
				}

				// For compatible endpoints, the actual middleware marshals the
				// converted native request and native handler decodes it again.
				raw, err := json.Marshal(options)
				if err != nil {
					t.Fatal(err)
				}
				var roundtrip map[string]any
				decode(t, string(raw), &roundtrip)

				// Mirror only the documented sampler precedence using actual
				// api.DefaultOptions and api.Options.FromMap, not Server/runner.
				effective := api.DefaultOptions()
				if err := effective.FromMap(map[string]any{"temperature": 0.4, "top_p": 0.6}); err != nil {
					t.Fatal(err)
				}
				if err := effective.FromMap(map[string]any{"temperature": 0.25, "top_p": 0.5}); err != nil {
					t.Fatal(err)
				}
				if err := effective.FromMap(roundtrip); err != nil {
					t.Fatal(err)
				}
				wantTemp, wantTop := float32(0.25), float32(0.5)
				omitted := p.name == "omitted" || p.name == "null"
				if omitted && old && endpoint != "native" {
					wantTemp = 1
				}
				if omitted && old && (endpoint == "chat" || endpoint == "completions") {
					wantTop = 1
				}
				if p.name == "zero" {
					wantTemp, wantTop = 0, 0
					if old && endpoint == "completions" {
						wantTop = 1
					}
				}
				if p.name == "explicit" {
					wantTemp, wantTop = 0.3, 0.7
				}
				if effective.Temperature != wantTemp || effective.TopP != wantTop {
					t.Fatalf("effective %v/%v, want %v/%v", effective.Temperature, effective.TopP, wantTemp, wantTop)
				}
				// JSON output for the response metadata is not the sampler.
				// Old metadata reports 1 for omitted values even if model top_p wins.
				if endpoint == "responses" && omitted {
					if old && (echo["temperature"] != float64(1) || echo["top_p"] != float64(1)) {
						t.Fatalf("old response echo: %v", echo)
					}
					if !old && (echo["temperature"] != nil || echo["top_p"] != nil) {
						t.Fatalf("new response echo: %v", echo)
					}
				}
				out, e := json.Marshal(map[string]any{"temperature": roundtrip["temperature"], "top_p": roundtrip["top_p"]})
				if e != nil {
					t.Fatal(e)
				}
				// Distinguish omitted keys from native explicit null.
				_, tempPresent := roundtrip["temperature"]
				_, topPresent := roundtrip["top_p"]
				wantTempPresent, wantTopPresent := !omitted, !omitted
				if p.name == "null" && endpoint == "native" {
					wantTempPresent, wantTopPresent = true, true
				}
				if old && omitted && endpoint != "native" {
					wantTempPresent = true
				}
				if old && omitted && (endpoint == "chat" || endpoint == "completions") {
					wantTopPresent = true
				}
				if tempPresent != wantTempPresent || topPresent != wantTopPresent {
					t.Fatalf("option presence = %t/%t, want %t/%t", tempPresent, topPresent, wantTempPresent, wantTopPresent)
				}
				fmt.Printf("%s/%s converted=%s present=%t/%t effective=%.2f/%.2f", endpoint, p.name, out, tempPresent, topPresent, effective.Temperature, effective.TopP)
				if endpoint == "responses" {
					fmt.Printf(" echo=%v/%v", echo["temperature"], echo["top_p"])
				}
				fmt.Println()
			})
		}
	}
}
