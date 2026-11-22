{{/*
Полное имя чарта
*/}}
{{- define "tutorpupil.fullname" -}}
{{- printf "%s-%s" .Release.Name .Chart.Name | trunc 63 | trimSuffix "-" -}}
{{- end -}}

{{/*
Метки для ресурсов
*/}}
{{- define "tutorpupil.labels" -}}
app.kubernetes.io/name: {{ .Chart.Name }}
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
helm.sh/chart: {{ printf "%s-%s" .Chart.Name .Chart.Version }}
{{- end -}}

{{/*
Селектор для DB
*/}}
{{- define "tutorpupil.db.selectorLabels" -}}
app.kubernetes.io/name: {{ .Chart.Name }}-db
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}

{{/*
Селектор для API
*/}}
{{- define "tutorpupil.api.selectorLabels" -}}
app.kubernetes.io/name: {{ .Chart.Name }}-api
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}